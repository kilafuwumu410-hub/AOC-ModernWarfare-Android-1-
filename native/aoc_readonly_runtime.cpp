#include "aoc_readonly_runtime.h"
#include <algorithm>
#include <atomic>
#include <cstddef>
#include <cstdint>
#include <cstring>
#include <dlfcn.h>
#include <limits>
#include <mutex>
#include <pthread.h>
#include <string>
#include <unordered_map>
#include <vector>
#if defined(__GNUC__)
#define AOC_EXPORT __attribute__((visibility("default")))
#else
#define AOC_EXPORT
#endif
namespace {
using Object=void; using Class=void; using Field=void; using Type=void; using MethodInfo=void;
using DomainGetFn=void*(*)(); using ThreadCurrentFn=void*(*)(); using ThreadAttachFn=void*(*)(void*);
using ThreadDetachFn=void(*)(void*); using IsVmThreadFn=bool(*)(void*);
using DomainGetAssembliesFn=const void**(*)(const void*,std::size_t*);
using AssemblyGetImageFn=const void*(*)(const void*); using ImageGetNameFn=const char*(*)(const void*);
using ClassFromNameFn=Class*(*)(const void*,const char*,const char*); using ClassFromTypeFn=Class*(*)(const Type*);
using ClassGetTypeFn=const Type*(*)(Class*); using TypeGetObjectFn=Object*(*)(const Type*);
using RuntimeInvokeFn=Object*(*)(const MethodInfo*,void*,void**,Object**);
using ClassGetMethodsFn=const MethodInfo*(*)(Class*,void**); using MethodGetNameFn=const char*(*)(const MethodInfo*);
using MethodGetFlagsFn=std::uint32_t(*)(const MethodInfo*,std::uint32_t*);
using MethodGetParamCountFn=std::uint32_t(*)(const MethodInfo*); using MethodGetParamFn=const Type*(*)(const MethodInfo*,std::uint32_t);
using MethodGetReturnTypeFn=const Type*(*)(const MethodInfo*); using ObjectGetClassFn=Class*(*)(Object*);
using ClassGetNameFn=const char*(*)(Class*); using ClassGetNamespaceFn=const char*(*)(Class*);
using ClassGetParentFn=Class*(*)(Class*); using ClassIsValueTypeFn=bool(*)(const Class*);
using ClassGetElementClassFn=Class*(*)(Class*); using ClassIsAssignableFromFn=bool(*)(Class*,Class*);
using ClassGetFieldFromNameFn=Field*(*)(Class*,const char*); using FieldGetFlagsFn=std::int32_t(*)(Field*);
using FieldGetTypeFn=const Type*(*)(Field*); using TypeGetNameFn=char*(*)(const Type*);
using FieldGetValueFn=void(*)(Object*,Field*,void*); using FieldStaticGetValueFn=void(*)(Field*,void*);
using StringLengthFn=std::int32_t(*)(Object*); using StringCharsFn=char16_t*(*)(Object*);
using GcHandleNewFn=std::uint32_t(*)(Object*,bool); using GcHandleGetTargetFn=Object*(*)(std::uint32_t);
using GcHandleFreeFn=void(*)(std::uint32_t); using ArrayLengthFn=std::uint32_t(*)(Object*);
using ArrayElementSizeFn=std::int32_t(*)(const Class*); using ArrayHeaderSizeFn=std::uint32_t(*)();
using ObjectGetSizeFn=std::uint32_t(*)(Object*); using FreeFn=void(*)(void*);
struct Api {
 DomainGetFn domain_get{}; ThreadCurrentFn thread_current{}; ThreadAttachFn thread_attach{}; ThreadDetachFn thread_detach{}; IsVmThreadFn is_vm_thread{};
 DomainGetAssembliesFn domain_get_assemblies{}; AssemblyGetImageFn assembly_get_image{}; ImageGetNameFn image_get_name{};
 ClassFromNameFn class_from_name{}; ClassFromTypeFn class_from_type{}; ClassGetTypeFn class_get_type{}; TypeGetObjectFn type_get_object{}; RuntimeInvokeFn runtime_invoke{};
 ClassGetMethodsFn class_get_methods{}; MethodGetNameFn method_get_name{}; MethodGetFlagsFn method_get_flags{}; MethodGetParamCountFn method_get_param_count{};
 MethodGetParamFn method_get_param{}; MethodGetReturnTypeFn method_get_return_type{}; ObjectGetClassFn object_get_class{};
 ClassGetNameFn class_get_name{}; ClassGetNamespaceFn class_get_namespace{}; ClassGetParentFn class_get_parent{};
 ClassIsValueTypeFn class_is_valuetype{}; ClassGetElementClassFn class_get_element_class{}; ClassIsAssignableFromFn class_is_assignable_from{};
 ClassGetFieldFromNameFn class_get_field_from_name{}; FieldGetFlagsFn field_get_flags{}; FieldGetTypeFn field_get_type{}; TypeGetNameFn type_get_name{};
 FieldGetValueFn field_get_value{}; FieldStaticGetValueFn field_static_get_value{}; StringLengthFn string_length{}; StringCharsFn string_chars{};
 GcHandleNewFn gchandle_new{}; GcHandleGetTargetFn gchandle_get_target{}; GcHandleFreeFn gchandle_free{};
 ArrayLengthFn array_length{}; ArrayElementSizeFn array_element_size{}; ArrayHeaderSizeFn array_header_size{}; ObjectGetSizeFn object_get_size{}; FreeFn il2cpp_free{};
};
struct HandleRecord { std::uint32_t gc_handle{}; std::string expected_type; };
void* g_library=nullptr; bool g_owns_library=false; Api g_api{}; bool g_ready=false;
void* g_preflight_library=nullptr; bool g_preflight_owns_library=false; bool g_preflight_ok=false; Api g_preflight_api{};
bool g_unity_main_thread_marked=false; pthread_t g_unity_main_thread{}; std::mutex g_mutex;
std::unordered_map<std::uint64_t,HandleRecord> g_handles; std::atomic<std::uint64_t> g_next_token{1};
enum Status:int { OK=0, ERR_NOT_INITIALIZED=10, ERR_DOMAIN_NOT_READY=11, ERR_THREAD_ATTACH=12, ERR_NOT_VM_THREAD=13,
 ERR_INVALID_ARGUMENT=20, ERR_NULL_OBJECT=21, ERR_TYPE_MISMATCH=22, ERR_HANDLE_NOT_FOUND=23, ERR_FIELD_NOT_FOUND=24,
 ERR_STATIC_FIELD=25, ERR_FIELD_TYPE=26, ERR_BUFFER_TOO_SMALL=27, ERR_COLLECTION_SHAPE=28, ERR_CAPACITY=29,
 ERR_MAIN_THREAD_NOT_VERIFIED=14, ERR_NATIVE_API_MISSING=30, ERR_INTERNAL=31, ERR_SCENE_QUERY_EXCEPTION=32, ERR_AMBIGUOUS_SCENE_OBJECT=33 };
template<typename T> bool resolve(void* lib,const char* name,T& fn){fn=reinterpret_cast<T>(dlsym(lib,name));return fn!=nullptr;}
bool resolve_all(void* lib,Api& a){
#define AOC_RESOLVE(member,symbol) if(!resolve(lib,symbol,a.member)) return false
 AOC_RESOLVE(domain_get,"il2cpp_domain_get"); AOC_RESOLVE(thread_current,"il2cpp_thread_current"); AOC_RESOLVE(thread_attach,"il2cpp_thread_attach");
 AOC_RESOLVE(thread_detach,"il2cpp_thread_detach"); AOC_RESOLVE(is_vm_thread,"il2cpp_is_vm_thread"); AOC_RESOLVE(domain_get_assemblies,"il2cpp_domain_get_assemblies");
 AOC_RESOLVE(assembly_get_image,"il2cpp_assembly_get_image"); AOC_RESOLVE(image_get_name,"il2cpp_image_get_name"); AOC_RESOLVE(class_from_name,"il2cpp_class_from_name");
 AOC_RESOLVE(class_from_type,"il2cpp_class_from_type"); AOC_RESOLVE(class_get_type,"il2cpp_class_get_type"); AOC_RESOLVE(type_get_object,"il2cpp_type_get_object");
 AOC_RESOLVE(runtime_invoke,"il2cpp_runtime_invoke"); AOC_RESOLVE(class_get_methods,"il2cpp_class_get_methods"); AOC_RESOLVE(method_get_name,"il2cpp_method_get_name");
 AOC_RESOLVE(method_get_flags,"il2cpp_method_get_flags"); AOC_RESOLVE(method_get_param_count,"il2cpp_method_get_param_count"); AOC_RESOLVE(method_get_param,"il2cpp_method_get_param");
 AOC_RESOLVE(method_get_return_type,"il2cpp_method_get_return_type"); AOC_RESOLVE(object_get_class,"il2cpp_object_get_class"); AOC_RESOLVE(class_get_name,"il2cpp_class_get_name");
 AOC_RESOLVE(class_get_namespace,"il2cpp_class_get_namespace"); AOC_RESOLVE(class_get_parent,"il2cpp_class_get_parent"); AOC_RESOLVE(class_is_valuetype,"il2cpp_class_is_valuetype");
 AOC_RESOLVE(class_get_element_class,"il2cpp_class_get_element_class"); AOC_RESOLVE(class_is_assignable_from,"il2cpp_class_is_assignable_from");
 AOC_RESOLVE(class_get_field_from_name,"il2cpp_class_get_field_from_name"); AOC_RESOLVE(field_get_flags,"il2cpp_field_get_flags"); AOC_RESOLVE(field_get_type,"il2cpp_field_get_type");
 AOC_RESOLVE(type_get_name,"il2cpp_type_get_name"); AOC_RESOLVE(field_get_value,"il2cpp_field_get_value"); AOC_RESOLVE(field_static_get_value,"il2cpp_field_static_get_value");
 AOC_RESOLVE(string_length,"il2cpp_string_length"); AOC_RESOLVE(string_chars,"il2cpp_string_chars"); AOC_RESOLVE(gchandle_new,"il2cpp_gchandle_new");
 AOC_RESOLVE(gchandle_get_target,"il2cpp_gchandle_get_target"); AOC_RESOLVE(gchandle_free,"il2cpp_gchandle_free"); AOC_RESOLVE(array_length,"il2cpp_array_length");
 AOC_RESOLVE(array_element_size,"il2cpp_array_element_size"); AOC_RESOLVE(array_header_size,"il2cpp_array_object_header_size"); AOC_RESOLVE(object_get_size,"il2cpp_object_get_size");
 AOC_RESOLVE(il2cpp_free,"il2cpp_free");
#undef AOC_RESOLVE
 return true;
}
struct ThreadScope {
 void* thread{}; bool attached_here{}; int status{ERR_INTERNAL};
 ThreadScope(){
  if(!g_ready){status=ERR_NOT_INITIALIZED;return;} void* domain=g_api.domain_get();
  if(!domain){status=ERR_DOMAIN_NOT_READY;return;} thread=g_api.thread_current();
  if(!thread){thread=g_api.thread_attach(domain);attached_here=thread!=nullptr;}
  if(!thread){status=ERR_THREAD_ATTACH;return;}
  if(!g_api.is_vm_thread(thread)){if(attached_here)g_api.thread_detach(thread);thread=nullptr;attached_here=false;status=ERR_NOT_VM_THREAD;return;}
  status=OK;
 }
 ~ThreadScope(){if(attached_here&&thread)g_api.thread_detach(thread);}
 explicit operator bool()const{return status==OK;}
};
std::string type_full_name(Class* k){
 if(!k)return{};const char* ns=g_api.class_get_namespace(k);const char* n=g_api.class_get_name(k);if(!n)return{};
 return(ns&&ns[0])?std::string(ns)+"."+n:std::string(n);
}
Class* find_class_in_assembly(const char* assembly,const char* full){
 if(!assembly||!assembly[0]||!full||!full[0])return nullptr;std::size_t count=0;
 const void** list=g_api.domain_get_assemblies(g_api.domain_get(),&count);if(!list||count==0||count>4096)return nullptr;
 const void* image=nullptr;
 for(std::size_t i=0;i<count;++i){if(!list[i])continue;const void* im=g_api.assembly_get_image(list[i]);if(!im)continue;
  const char* name=g_api.image_get_name(im);if(!name||std::strcmp(name,assembly)!=0)continue;if(image)return nullptr;image=im;}
 if(!image)return nullptr;const char* dot=std::strrchr(full,'.');const char* ns="";const char* name=full;std::string store;
 if(dot){store.assign(full,static_cast<std::size_t>(dot-full));ns=store.c_str();name=dot+1;}
 return g_api.class_from_name(image,ns,name);
}
Class* find_expected_class(const char* full){return find_class_in_assembly("Assembly-CSharp.dll",full);}
int require_unity_main_thread(){if(!g_unity_main_thread_marked)return ERR_MAIN_THREAD_NOT_VERIFIED;return pthread_equal(pthread_self(),g_unity_main_thread)?OK:ERR_MAIN_THREAD_NOT_VERIFIED;}
bool object_matches(Object* object,const char* expected){
 if(!object||!expected)return false;Class* actual=g_api.object_get_class(object);if(!actual)return false;
 Class* e=find_expected_class(expected);return e&&g_api.class_is_assignable_from(e,actual);
}
Field* find_instance_field(Class* k,const char* name){
 for(Class* cur=k;cur;cur=g_api.class_get_parent(cur)){Field* f=g_api.class_get_field_from_name(cur,name);if(!f)continue;
  constexpr std::uint32_t kStatic=0x0010u;if((g_api.field_get_flags(f)&kStatic)!=0)return nullptr;return f;}return nullptr;
}
Field* find_static_field(Class* k,const char* name){
 for(Class* cur=k;cur;cur=g_api.class_get_parent(cur)){Field* f=g_api.class_get_field_from_name(cur,name);if(!f)continue;
  constexpr std::uint32_t kStatic=0x0010u;if((g_api.field_get_flags(f)&kStatic)==0)return nullptr;return f;}return nullptr;
}
bool get_field_type(Field* f,std::string& out){
 if(!f)return false;const Type* t=g_api.field_get_type(f);if(!t)return false;char* raw=g_api.type_get_name(t);if(!raw)return false;out.assign(raw);g_api.il2cpp_free(raw);return true;
}
int read_object_reference_field(Object* object,const char* name,Object*& value,std::string* type_name=nullptr){
 value=nullptr;if(!object||!name||!name[0])return ERR_INVALID_ARGUMENT;Field* f=find_instance_field(g_api.object_get_class(object),name);
 if(!f)return ERR_FIELD_NOT_FOUND;const Type* ft=g_api.field_get_type(f);if(!ft)return ERR_FIELD_TYPE;Class* fc=g_api.class_from_type(ft);
 if(!fc||g_api.class_is_valuetype(fc))return ERR_FIELD_TYPE;std::string resolved;if(!get_field_type(f,resolved))return ERR_FIELD_TYPE;
 if(type_name)*type_name=resolved;g_api.field_get_value(object,f,&value);return OK;
}
std::string utf16_to_utf8(const char16_t* data,std::size_t len){
 std::string out;out.reserve(len*2);
 for(std::size_t i=0;i<len;++i){std::uint32_t cp=data[i];if(cp>=0xD800u&&cp<=0xDBFFu&&i+1<len){std::uint32_t lo=data[i+1];if(lo>=0xDC00u&&lo<=0xDFFFu){cp=0x10000u+((cp-0xD800u)<<10u)+(lo-0xDC00u);++i;}}
  if(cp<=0x7Fu)out.push_back(static_cast<char>(cp));
  else if(cp<=0x7FFu){out.push_back(static_cast<char>(0xC0u|(cp>>6u)));out.push_back(static_cast<char>(0x80u|(cp&0x3Fu)));}
  else if(cp<=0xFFFFu){out.push_back(static_cast<char>(0xE0u|(cp>>12u)));out.push_back(static_cast<char>(0x80u|((cp>>6u)&0x3Fu)));out.push_back(static_cast<char>(0x80u|(cp&0x3Fu)));}
  else{out.push_back(static_cast<char>(0xF0u|(cp>>18u)));out.push_back(static_cast<char>(0x80u|((cp>>12u)&0x3Fu)));out.push_back(static_cast<char>(0x80u|((cp>>6u)&0x3Fu)));out.push_back(static_cast<char>(0x80u|(cp&0x3Fu)));}}
 return out;
}
bool copy_text(const std::string& value,char* buffer,std::size_t cap,std::size_t* needed){
 if(needed)*needed=value.size()+1;if(!buffer||cap<value.size()+1)return false;std::memcpy(buffer,value.c_str(),value.size()+1);return true;
}
bool get_record(std::uint64_t token,HandleRecord& rec){auto it=g_handles.find(token);if(it==g_handles.end())return false;rec=it->second;return true;}
Object* resolve_target(const HandleRecord& rec){return rec.gc_handle?g_api.gchandle_get_target(rec.gc_handle):nullptr;}
} // namespace

extern "C" {
AOC_EXPORT int aoc_rt_abi_version_v1(){return 1;}
#if defined(__ANDROID__) && defined(__aarch64__)
#define AOC_BUILD_TARGET "arm64-v8a"
#elif defined(__aarch64__)
#define AOC_BUILD_TARGET "aarch64-host"
#else
#define AOC_BUILD_TARGET "host-test"
#endif
AOC_EXPORT const char* aoc_rt_build_id_v1(){return "AOCMW-0.3.22;abi=1;package=com.JoySparkGames.AgesofConflict;game=4.5.2;unity=6000.3.8f1;metadata=39;target=" AOC_BUILD_TARGET;}
// Stage-safe native preflight: dlopen + dlsym only. It does NOT call any IL2CPP API.
// The library handle and resolved function pointers are retained for the later Initialize stage.
AOC_EXPORT int aoc_rt_preflight_il2cpp_v1(){
 std::lock_guard<std::mutex> lock(g_mutex);
 if(g_ready||g_preflight_ok)return OK;
 void* lib=dlopen("libil2cpp.so",RTLD_NOW|RTLD_LOCAL);
 if(!lib)return ERR_NATIVE_API_MISSING;
 Api api{};
 if(!resolve_all(lib,api)){dlclose(lib);return ERR_NATIVE_API_MISSING;}
 g_preflight_library=lib;g_preflight_owns_library=true;g_preflight_api=api;g_preflight_ok=true;
 return OK;
}
AOC_EXPORT int aoc_rt_initialize_v1(void* existing){
 std::lock_guard<std::mutex> lock(g_mutex);if(g_ready)return OK;
 void* lib=existing;bool owns=false;
 if(!lib&&g_preflight_ok){lib=g_preflight_library;owns=g_preflight_owns_library;}
 if(!lib){lib=dlopen("libil2cpp.so",RTLD_NOW|RTLD_LOCAL);owns=lib!=nullptr;}
 if(!lib)return ERR_NATIVE_API_MISSING;
 Api api{};
 if(g_preflight_ok&&lib==g_preflight_library)api=g_preflight_api;
 else if(!resolve_all(lib,api)){if(owns)dlclose(lib);return ERR_NATIVE_API_MISSING;}
 if(g_preflight_ok&&lib==g_preflight_library){g_preflight_library=nullptr;g_preflight_owns_library=false;g_preflight_ok=false;g_preflight_api=Api{};}
 g_library=lib;g_owns_library=owns;g_api=api;g_ready=true;return OK;
}
AOC_EXPORT int aoc_rt_mark_unity_main_thread_v1(){
 std::lock_guard<std::mutex> lock(g_mutex);ThreadScope thread;if(!thread)return thread.status;
 if(!g_api.is_vm_thread(thread.thread))return ERR_NOT_VM_THREAD;g_unity_main_thread=pthread_self();g_unity_main_thread_marked=true;return OK;
}
AOC_EXPORT int aoc_rt_shutdown_v1(){
 std::lock_guard<std::mutex> lock(g_mutex);if(!g_ready)return OK;
 {ThreadScope thread;if(!thread)return thread.status;for(const auto& item:g_handles)if(item.second.gc_handle)g_api.gchandle_free(item.second.gc_handle);g_handles.clear();}
 g_ready=false;g_unity_main_thread_marked=false;g_api=Api{};if(g_owns_library&&g_library)dlclose(g_library);g_library=nullptr;g_owns_library=false;return OK;
}
AOC_EXPORT int aoc_rt_capture_object_v1(void* object,const char* expected,std::uint64_t* token_out){
 if(!object||!expected||!token_out)return ERR_INVALID_ARGUMENT;std::lock_guard<std::mutex> lock(g_mutex);
 int main_status=require_unity_main_thread();if(main_status!=OK)return main_status;ThreadScope thread;if(!thread)return thread.status;
 std::uint32_t gc=g_api.gchandle_new(object,false);if(!gc)return ERR_INTERNAL;Object* stable=g_api.gchandle_get_target(gc);
 if(!stable||!object_matches(stable,expected)){g_api.gchandle_free(gc);return ERR_TYPE_MISMATCH;}
 std::uint64_t token=g_next_token.fetch_add(1);if(token==0){g_api.gchandle_free(gc);return ERR_INTERNAL;}
 g_handles.emplace(token,HandleRecord{gc,expected});*token_out=token;return OK;
}
AOC_EXPORT int aoc_rt_mark_unity_main_thread_v1(){
 std::lock_guard<std::mutex> lock(g_mutex);ThreadScope thread;if(!thread)return thread.status;
 if(!g_api.is_vm_thread(thread.thread))return ERR_NOT_VM_THREAD;g_unity_main_thread=pthread_self();g_unity_main_thread_marked=true;return OK;
}
AOC_EXPORT int aoc_rt_shutdown_v1(){
 std::lock_guard<std::mutex> lock(g_mutex);if(!g_ready)return OK;
 {ThreadScope thread;if(!thread)return thread.status;for(const auto& item:g_handles)if(item.second.gc_handle)g_api.gchandle_free(item.second.gc_handle);g_handles.clear();}
 g_ready=false;g_unity_main_thread_marked=false;g_api=Api{};if(g_owns_library&&g_library)dlclose(g_library);g_library=nullptr;g_owns_library=false;return OK;
}
AOC_EXPORT int aoc_rt_capture_object_v1(void* object,const char* expected,std::uint64_t* token_out){
 if(!object||!expected||!token_out)return ERR_INVALID_ARGUMENT;std::lock_guard<std::mutex> lock(g_mutex);
 int main_status=require_unity_main_thread();if(main_status!=OK)return main_status;ThreadScope thread;if(!thread)return thread.status;
 std::uint32_t gc=g_api.gchandle_new(object,false);if(!gc)return ERR_INTERNAL;Object* stable=g_api.gchandle_get_target(gc);
 if(!stable||!object_matches(stable,expected)){g_api.gchandle_free(gc);return ERR_TYPE_MISMATCH;}
 std::uint64_t token=g_next_token.fetch_add(1);if(token==0){g_api.gchandle_free(gc);return ERR_INTERNAL;}
 g_handles.emplace(token,HandleRecord{gc,expected});*token_out=token;return OK;
}
AOC_EXPORT int aoc_rt_find_unique_scene_object_v1(const char* expected,std::uint64_t* token_out){
 if(!expected||!expected[0]||!token_out)return ERR_INVALID_ARGUMENT;std::lock_guard<std::mutex> lock(g_mutex);
 int main_status=require_unity_main_thread();if(main_status!=OK)return main_status;ThreadScope thread;if(!thread)return thread.status;
 Class* target=find_expected_class(expected);Class* unity=find_class_in_assembly("UnityEngine.CoreModule.dll","UnityEngine.Object");
 if(!target||!unity||!g_api.class_is_assignable_from(unity,target))return ERR_TYPE_MISMATCH;
 const MethodInfo* chosen=nullptr;void* iterator=nullptr;const MethodInfo* method=nullptr;
 while((method=g_api.class_get_methods(unity,&iterator))!=nullptr){
  const char* name=g_api.method_get_name(method);if(!name||std::strcmp(name,"FindObjectsByType")!=0)continue;
  std::uint32_t impl=0;std::uint32_t flags=g_api.method_get_flags(method,&impl);if((flags&0x0010u)==0||g_api.method_get_param_count(method)!=3)continue;
  const char* params[3]={"System.Type","UnityEngine.FindObjectsInactive","UnityEngine.FindObjectsSortMode"};bool matches=true;
  for(std::uint32_t i=0;i<3;++i){const Type* pt=g_api.method_get_param(method,i);char* pn=pt?g_api.type_get_name(pt):nullptr;
   bool m=pn&&std::strcmp(pn,params[i])==0;if(pn)g_api.il2cpp_free(pn);if(!m){matches=false;break;}}
  if(!matches)continue;const Type* rt=g_api.method_get_return_type(method);char* rn=rt?g_api.type_get_name(rt):nullptr;
  bool returns_array=rn&&std::strcmp(rn,"UnityEngine.Object[]")==0;if(rn)g_api.il2cpp_free(rn);if(!returns_array)continue;
  if(chosen)return ERR_AMBIGUOUS_SCENE_OBJECT;chosen=method;
 }
 if(!chosen)return ERR_NATIVE_API_MISSING;const Type* target_type=g_api.class_get_type(target);Object* reflection_type=target_type?g_api.type_get_object(target_type):nullptr;
 if(!reflection_type)return ERR_TYPE_MISMATCH;std::uint32_t type_gc=g_api.gchandle_new(reflection_type,false);if(!type_gc)return ERR_INTERNAL;
 reflection_type=g_api.gchandle_get_target(type_gc);if(!reflection_type){g_api.gchandle_free(type_gc);return ERR_NULL_OBJECT;}
 std::int32_t inactive=0,sort=0;void* args[3]={reflection_type,&inactive,&sort};Object* exception=nullptr;
 Object* array=g_api.runtime_invoke(chosen,nullptr,args,&exception);
 if(exception){g_api.gchandle_free(type_gc);return ERR_SCENE_QUERY_EXCEPTION;}if(!array){g_api.gchandle_free(type_gc);return ERR_NULL_OBJECT;}
 std::uint32_t array_gc=g_api.gchandle_new(array,false);if(!array_gc){g_api.gchandle_free(type_gc);return ERR_INTERNAL;}
 Object* stable=g_api.gchandle_get_target(array_gc);Class* array_class=stable?g_api.object_get_class(stable):nullptr;
 Class* element=array_class?g_api.class_get_element_class(array_class):nullptr;std::uintptr_t length=stable?g_api.array_length(stable):0;
 std::int32_t element_size=array_class?g_api.array_element_size(array_class):0;std::uint32_t header=array_class?g_api.array_header_size():0;
 std::uint32_t object_size=stable?g_api.object_get_size(stable):0;
 if(!stable||!element||g_api.class_is_valuetype(element)||!g_api.class_is_assignable_from(element,target)||
  element_size!=static_cast<std::int32_t>(sizeof(void*))||length>100000||header<sizeof(void*)*2||
  header+length*sizeof(void*)>object_size){g_api.gchandle_free(array_gc);g_api.gchandle_free(type_gc);return ERR_COLLECTION_SHAPE;}
 std::uint32_t pinned=g_api.gchandle_new(stable,true);if(!pinned){g_api.gchandle_free(array_gc);g_api.gchandle_free(type_gc);return ERR_INTERNAL;}
 Object* pinned_array=g_api.gchandle_get_target(pinned);const auto* data=reinterpret_cast<const std::uint8_t*>(pinned_array)+header;
 Object* unique=nullptr;std::uint32_t matches=0;
 for(std::uintptr_t i=0;i<length;++i){Object* item=nullptr;std::memcpy(&item,data+static_cast<std::size_t>(i)*sizeof(void*),sizeof(item));if(!item)continue;
  Class* actual=g_api.object_get_class(item);if(actual&&g_api.class_is_assignable_from(target,actual)){unique=item;++matches;if(matches>1)break;}}
 int result=OK;if(matches==0)result=ERR_NULL_OBJECT;else if(matches>1)result=ERR_AMBIGUOUS_SCENE_OBJECT;
 else{std::uint32_t gc=g_api.gchandle_new(unique,false);if(!gc)result=ERR_INTERNAL;else{std::uint64_t token=g_next_token.fetch_add(1);
  if(token==0){g_api.gchandle_free(gc);result=ERR_INTERNAL;}else{g_handles.emplace(token,HandleRecord{gc,expected});*token_out=token;}}}
 g_api.gchandle_free(pinned);g_api.gchandle_free(array_gc);g_api.gchandle_free(type_gc);return result;
}
AOC_EXPORT int aoc_rt_release_handle_v1(std::uint64_t token){
 std::lock_guard<std::mutex> lock(g_mutex);if(!g_ready)return ERR_HANDLE_NOT_FOUND;ThreadScope thread;if(!thread)return thread.status;
 auto it=g_handles.find(token);if(it==g_handles.end())return ERR_HANDLE_NOT_FOUND;g_api.gchandle_free(it->second.gc_handle);g_handles.erase(it);return OK;
}
AOC_EXPORT int aoc_rt_get_class_name_v1(std::uint64_t token,char* buffer,std::size_t cap,std::size_t* needed){
 std::lock_guard<std::mutex> lock(g_mutex);int m=require_unity_main_thread();if(m!=OK)return m;ThreadScope thread;if(!thread)return thread.status;
 HandleRecord rec;if(!get_record(token,rec))return ERR_HANDLE_NOT_FOUND;Object* object=resolve_target(rec);if(!object)return ERR_HANDLE_NOT_FOUND;
 return copy_text(type_full_name(g_api.object_get_class(object)),buffer,cap,needed)?OK:ERR_BUFFER_TOO_SMALL;
}
AOC_EXPORT int aoc_rt_get_field_type_v1(std::uint64_t token,const char* name,char* buffer,std::size_t cap,std::size_t* needed){
 if(!name)return ERR_INVALID_ARGUMENT;std::lock_guard<std::mutex> lock(g_mutex);int m=require_unity_main_thread();if(m!=OK)return m;
 ThreadScope thread;if(!thread)return thread.status;HandleRecord rec;if(!get_record(token,rec))return ERR_HANDLE_NOT_FOUND;
 Object* object=resolve_target(rec);if(!object)return ERR_HANDLE_NOT_FOUND;Field* field=find_instance_field(g_api.object_get_class(object),name);
 if(!field)return ERR_FIELD_NOT_FOUND;std::string type;if(!get_field_type(field,type))return ERR_FIELD_TYPE;
 return copy_text(type,buffer,cap,needed)?OK:ERR_BUFFER_TOO_SMALL;
}
AOC_EXPORT int aoc_rt_read_int32_field_v1(std::uint64_t token,const char* name,std::int32_t* out){
 if(!name||!out)return ERR_INVALID_ARGUMENT;std::lock_guard<std::mutex> lock(g_mutex);int m=require_unity_main_thread();if(m!=OK)return m;
 ThreadScope thread;if(!thread)return thread.status;HandleRecord rec;if(!get_record(token,rec))return ERR_HANDLE_NOT_FOUND;Object* object=resolve_target(rec);if(!object)return ERR_HANDLE_NOT_FOUND;
 Field* f=find_instance_field(g_api.object_get_class(object),name);if(!f)return ERR_FIELD_NOT_FOUND;std::string type;if(!get_field_type(f,type))return ERR_FIELD_TYPE;
 if(type!="System.Int32"&&type!="int")return ERR_FIELD_TYPE;std::int32_t value=0;g_api.field_get_value(object,f,&value);*out=value;return OK;
}
AOC_EXPORT int aoc_rt_read_bool_field_v1(std::uint64_t token,const char* name,std::uint8_t* out){
 if(!name||!out)return ERR_INVALID_ARGUMENT;std::lock_guard<std::mutex> lock(g_mutex);int m=require_unity_main_thread();if(m!=OK)return m;
 ThreadScope thread;if(!thread)return thread.status;HandleRecord rec;if(!get_record(token,rec))return ERR_HANDLE_NOT_FOUND;Object* object=resolve_target(rec);if(!object)return ERR_HANDLE_NOT_FOUND;
 Field* f=find_instance_field(g_api.object_get_class(object),name);if(!f)return ERR_FIELD_NOT_FOUND;std::string type;if(!get_field_type(f,type))return ERR_FIELD_TYPE;
 if(type!="System.Boolean"&&type!="bool")return ERR_FIELD_TYPE;std::uint8_t value=0;g_api.field_get_value(object,f,&value);*out=value?1:0;return OK;
}
AOC_EXPORT int aoc_rt_read_string_field_v1(std::uint64_t token,const char* name,char* buffer,std::size_t cap,std::size_t* needed){
 if(!name)return ERR_INVALID_ARGUMENT;std::lock_guard<std::mutex> lock(g_mutex);int m=require_unity_main_thread();if(m!=OK)return m;
 ThreadScope thread;if(!thread)return thread.status;HandleRecord rec;if(!get_record(token,rec))return ERR_HANDLE_NOT_FOUND;Object* object=resolve_target(rec);if(!object)return ERR_HANDLE_NOT_FOUND;
 Field* f=find_instance_field(g_api.object_get_class(object),name);if(!f)return ERR_FIELD_NOT_FOUND;std::string type;
 if(!get_field_type(f,type)||(type!="System.String"&&type!="string"))return ERR_FIELD_TYPE;Object* value=nullptr;g_api.field_get_value(object,f,&value);
 if(!value)return copy_text(std::string(),buffer,cap,needed)?OK:ERR_BUFFER_TOO_SMALL;std::uint32_t gc=g_api.gchandle_new(value,false);if(!gc)return ERR_INTERNAL;
 Object* stable=g_api.gchandle_get_target(gc);if(!stable){g_api.gchandle_free(gc);return ERR_INTERNAL;}std::int32_t len=g_api.string_length(stable);
 if(len<0||len>1000000){g_api.gchandle_free(gc);return ERR_INTERNAL;}const char16_t* chars=g_api.string_chars(stable);
 if(!chars&&len!=0){g_api.gchandle_free(gc);return ERR_INTERNAL;}std::string utf8=utf16_to_utf8(chars,static_cast<std::size_t>(len));g_api.gchandle_free(gc);
 return copy_text(utf8,buffer,cap,needed)?OK:ERR_BUFFER_TOO_SMALL;
}
AOC_EXPORT int aoc_rt_read_static_object_field_v1(const char* owner,const char* name,const char* expected,std::uint64_t* out){
 if(!owner||!owner[0]||!name||!name[0]||!expected||!expected[0]||!out)return ERR_INVALID_ARGUMENT;
 std::lock_guard<std::mutex> lock(g_mutex);int m=require_unity_main_thread();if(m!=OK)return m;ThreadScope thread;if(!thread)return thread.status;
 Class* owner_class=find_expected_class(owner);if(!owner_class)return ERR_TYPE_MISMATCH;Field* f=find_static_field(owner_class,name);if(!f)return ERR_FIELD_NOT_FOUND;
 const Type* ft=g_api.field_get_type(f);Class* vc=ft?g_api.class_from_type(ft):nullptr;Class* ec=find_expected_class(expected);
 if(!vc||!ec||g_api.class_is_valuetype(vc)||!g_api.class_is_assignable_from(ec,vc))return ERR_FIELD_TYPE;
 Object* value=nullptr;g_api.field_static_get_value(f,&value);if(!value)return ERR_NULL_OBJECT;if(!object_matches(value,expected))return ERR_TYPE_MISMATCH;
 std::uint32_t gc=g_api.gchandle_new(value,false);if(!gc)return ERR_INTERNAL;std::uint64_t token=g_next_token.fetch_add(1);
 if(token==0){g_api.gchandle_free(gc);return ERR_INTERNAL;}g_handles.emplace(token,HandleRecord{gc,expected});*out=token;return OK;
}
AOC_EXPORT int aoc_rt_read_object_field_v1(std::uint64_t token,const char* name,const char* expected,std::uint64_t* out){
 if(!name||!expected||!out)return ERR_INVALID_ARGUMENT;std::lock_guard<std::mutex> lock(g_mutex);int m=require_unity_main_thread();if(m!=OK)return m;
 ThreadScope thread;if(!thread)return thread.status;HandleRecord rec;if(!get_record(token,rec))return ERR_HANDLE_NOT_FOUND;Object* owner=resolve_target(rec);if(!owner)return ERR_HANDLE_NOT_FOUND;
 Object* value=nullptr;std::string actual;int fs=read_object_reference_field(owner,name,value,&actual);if(fs!=OK)return fs;
 if(actual=="System.String"||actual=="string")return ERR_FIELD_TYPE;if(!value)return ERR_NULL_OBJECT;
 std::uint32_t gc=g_api.gchandle_new(value,false);if(!gc)return ERR_INTERNAL;Object* stable=g_api.gchandle_get_target(gc);
 if(!stable||!object_matches(stable,expected)){g_api.gchandle_free(gc);return ERR_TYPE_MISMATCH;}
 std::uint64_t nt=g_next_token.fetch_add(1);if(nt==0){g_api.gchandle_free(gc);return ERR_INTERNAL;}g_handles.emplace(nt,HandleRecord{gc,expected});*out=nt;return OK;
}
AOC_EXPORT int aoc_rt_read_object_list_field_v1(std::uint64_t token,const char* name,const char* expected,std::uint64_t* outputs,std::size_t capacity,std::size_t* count_out){
 if(!name||!expected||!count_out)return ERR_INVALID_ARGUMENT;std::lock_guard<std::mutex> lock(g_mutex);int m=require_unity_main_thread();if(m!=OK)return m;
 ThreadScope thread;if(!thread)return thread.status;HandleRecord rec;if(!get_record(token,rec))return ERR_HANDLE_NOT_FOUND;Object* owner=resolve_target(rec);if(!owner)return ERR_HANDLE_NOT_FOUND;
 Object* list=nullptr;std::string list_type;int fs=read_object_reference_field(owner,name,list,&list_type);if(fs!=OK)return fs;if(!list){*count_out=0;return OK;}
 std::uint32_t list_gc=g_api.gchandle_new(list,false);if(!list_gc)return ERR_INTERNAL;Object* stable=g_api.gchandle_get_target(list_gc);
 if(!stable){g_api.gchandle_free(list_gc);return ERR_INTERNAL;}Class* lc=g_api.object_get_class(stable);
 if(type_full_name(lc)!="System.Collections.Generic.List`1"){g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}
 Field* sizef=find_instance_field(lc,"_size");Field* itemsf=find_instance_field(lc,"_items");if(!sizef||!itemsf){g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}
 std::string st,it;if(!get_field_type(sizef,st)||st!="System.Int32"||!get_field_type(itemsf,it)||it.size()<3||it.substr(it.size()-2)!="[]"){g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}
 std::int32_t size=-1;g_api.field_get_value(stable,sizef,&size);Object* array=nullptr;g_api.field_get_value(stable,itemsf,&array);
 if(size<0||size>2000000){g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}if(size==0){*count_out=0;g_api.gchandle_free(list_gc);return OK;}
 if(!array){g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}std::uint32_t array_gc=g_api.gchandle_new(array,true);
 if(!array_gc){g_api.gchandle_free(list_gc);return ERR_INTERNAL;}Object* stable_array=g_api.gchandle_get_target(array_gc);
 if(!stable_array){g_api.gchandle_free(array_gc);g_api.gchandle_free(list_gc);return ERR_INTERNAL;}
 Class* ac=g_api.object_get_class(stable_array);Class* elem=ac?g_api.class_get_element_class(ac):nullptr;
 std::uintptr_t length=g_api.array_length(stable_array);std::int32_t es=g_api.array_element_size(ac);std::uint32_t hs=g_api.array_header_size(),os=g_api.object_get_size(stable_array);
 if(!elem||g_api.class_is_valuetype(elem)||length<static_cast<std::uint32_t>(size)||es!=static_cast<std::int32_t>(sizeof(void*))||hs<sizeof(void*)*2||
  hs+static_cast<std::uintptr_t>(size)*es>os){g_api.gchandle_free(array_gc);g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}
 Class* expected_class=find_expected_class(expected);if(!expected_class){g_api.gchandle_free(array_gc);g_api.gchandle_free(list_gc);return ERR_TYPE_MISMATCH;}
 std::vector<std::uint32_t> created;created.reserve(static_cast<std::size_t>(size));const auto* data=reinterpret_cast<const std::uint8_t*>(stable_array)+hs;
 for(std::int32_t i=0;i<size;++i){Object* item=nullptr;std::memcpy(&item,data+static_cast<std::size_t>(i)*es,sizeof(item));if(!item)continue;Class* actual=g_api.object_get_class(item);
  if(!actual||!g_api.class_is_assignable_from(expected_class,actual)){for(auto gc:created)g_api.gchandle_free(gc);g_api.gchandle_free(array_gc);g_api.gchandle_free(list_gc);return ERR_TYPE_MISMATCH;}
  std::uint32_t gc=g_api.gchandle_new(item,false);if(!gc){for(auto p:created)g_api.gchandle_free(p);g_api.gchandle_free(array_gc);g_api.gchandle_free(list_gc);return ERR_INTERNAL;}created.push_back(gc);}
 g_api.gchandle_free(array_gc);g_api.gchandle_free(list_gc);*count_out=created.size();
 if(created.size()>capacity||(!outputs&&!created.empty())){for(auto gc:created)g_api.gchandle_free(gc);return ERR_CAPACITY;}
 for(std::size_t i=0;i<created.size();++i){std::uint64_t nt=g_next_token.fetch_add(1);if(nt==0){for(auto gc:created)g_api.gchandle_free(gc);return ERR_INTERNAL;}
  g_handles.emplace(nt,HandleRecord{created[i],expected});outputs[i]=nt;}return OK;
}
AOC_EXPORT int aoc_rt_read_int32_list_field_v1(std::uint64_t token,const char* name,std::int32_t* outputs,std::size_t capacity,std::size_t* count_out){
 if(!name||!count_out)return ERR_INVALID_ARGUMENT;std::lock_guard<std::mutex> lock(g_mutex);int m=require_unity_main_thread();if(m!=OK)return m;
 ThreadScope thread;if(!thread)return thread.status;HandleRecord rec;if(!get_record(token,rec))return ERR_HANDLE_NOT_FOUND;Object* owner=resolve_target(rec);if(!owner)return ERR_HANDLE_NOT_FOUND;
 Object* list=nullptr;std::string ft;int fs=read_object_reference_field(owner,name,list,&ft);if(fs!=OK)return fs;if(!list){*count_out=0;return OK;}
 std::uint32_t list_gc=g_api.gchandle_new(list,false);if(!list_gc)return ERR_INTERNAL;Object* stable=g_api.gchandle_get_target(list_gc);
 if(!stable){g_api.gchandle_free(list_gc);return ERR_INTERNAL;}Class* lc=g_api.object_get_class(stable);
 if(!lc||type_full_name(lc)!="System.Collections.Generic.List`1"){g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}
 Field* sizef=find_instance_field(lc,"_size");Field* itemsf=find_instance_field(lc,"_items");if(!sizef||!itemsf){g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}
 std::string st,it;if(!get_field_type(sizef,st)||st!="System.Int32"||!get_field_type(itemsf,it)||it.size()<3||it.substr(it.size()-2)!="[]"){g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}
 std::int32_t size=-1;g_api.field_get_value(stable,sizef,&size);Object* array=nullptr;g_api.field_get_value(stable,itemsf,&array);
 if(size<0||size>2000000){g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}*count_out=static_cast<std::size_t>(size);
 if(size==0){g_api.gchandle_free(list_gc);return OK;}if(static_cast<std::size_t>(size)>capacity||!outputs){g_api.gchandle_free(list_gc);return ERR_CAPACITY;}
 if(!array){g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}std::uint32_t array_gc=g_api.gchandle_new(array,true);
 if(!array_gc){g_api.gchandle_free(list_gc);return ERR_INTERNAL;}Object* arr=g_api.gchandle_get_target(array_gc);
 if(!arr){g_api.gchandle_free(array_gc);g_api.gchandle_free(list_gc);return ERR_INTERNAL;}
 Class* ac=g_api.object_get_class(arr);Class* elem=ac?g_api.class_get_element_class(ac):nullptr;std::uintptr_t len=g_api.array_length(arr);
 std::int32_t es=g_api.array_element_size(ac);std::uint32_t hs=g_api.array_header_size(),os=g_api.object_get_size(arr);
 bool exact=elem&&g_api.class_is_valuetype(elem)&&type_full_name(elem)=="System.Int32";
 if(!exact||len<static_cast<std::uint32_t>(size)||es!=static_cast<std::int32_t>(sizeof(std::int32_t))||hs<sizeof(void*)*2||
  hs+static_cast<std::uintptr_t>(size)*sizeof(std::int32_t)>os){g_api.gchandle_free(array_gc);g_api.gchandle_free(list_gc);return ERR_COLLECTION_SHAPE;}
 const auto* data=reinterpret_cast<const std::uint8_t*>(arr)+hs;
 for(std::int32_t i=0;i<size;++i)std::memcpy(&outputs[i],data+static_cast<std::size_t>(i)*sizeof(std::int32_t),sizeof(std::int32_t));
 g_api.gchandle_free(array_gc);g_api.gchandle_free(list_gc);return OK;
}
AOC_EXPORT const char* aoc_rt_status_name_v1(int status){
 switch(status){
 case OK:return "OK";case ERR_NOT_INITIALIZED:return "NOT_INITIALIZED";case ERR_DOMAIN_NOT_READY:return "DOMAIN_NOT_READY";
 case ERR_THREAD_ATTACH:return "THREAD_ATTACH_FAILED";case ERR_NOT_VM_THREAD:return "NOT_VM_THREAD";case ERR_MAIN_THREAD_NOT_VERIFIED:return "UNITY_MAIN_THREAD_NOT_VERIFIED";
 case ERR_INVALID_ARGUMENT:return "INVALID_ARGUMENT";case ERR_NULL_OBJECT:return "NULL_OBJECT";case ERR_TYPE_MISMATCH:return "TYPE_MISMATCH";
 case ERR_HANDLE_NOT_FOUND:return "HANDLE_NOT_FOUND";case ERR_FIELD_NOT_FOUND:return "FIELD_NOT_FOUND_OR_STATIC";case ERR_STATIC_FIELD:return "STATIC_FIELD";
 case ERR_FIELD_TYPE:return "FIELD_TYPE_MISMATCH";case ERR_BUFFER_TOO_SMALL:return "BUFFER_TOO_SMALL";case ERR_COLLECTION_SHAPE:return "UNSUPPORTED_COLLECTION_LAYOUT";
 case ERR_CAPACITY:return "OUTPUT_CAPACITY_TOO_SMALL";case ERR_NATIVE_API_MISSING:return "IL2CPP_API_MISSING";case ERR_SCENE_QUERY_EXCEPTION:return "UNITY_SCENE_QUERY_EXCEPTION";
 case ERR_AMBIGUOUS_SCENE_OBJECT:return "AMBIGUOUS_SCENE_OBJECT";default:return "INTERNAL_ERROR";}
}
} // extern "C"