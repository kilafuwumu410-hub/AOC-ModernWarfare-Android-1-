#include <cstddef>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <dlfcn.h>
#define AOC_EXPORT __attribute__((visibility("default")))
namespace {
using DomainGetFn=void*(*)();using ThreadCurrentFn=void*(*)();using ThreadAttachFn=void*(*)(void*);using ThreadDetachFn=void(*)(void*);
using IsVmThreadFn=bool(*)(void*);using DomainGetAssembliesFn=const void**(*)(void*,std::size_t*);using AssemblyGetImageFn=void*(*)(const void*);
using ImageGetNameFn=const char*(*)(void*);using ImageGetClassCountFn=std::size_t(*)(void*);using ImageGetClassFn=void*(*)(void*,std::size_t);
using ClassGetNameFn=const char*(*)(void*);using ClassGetNamespaceFn=const char*(*)(void*);
struct Api {DomainGetFn domain_get{};ThreadCurrentFn thread_current{};ThreadAttachFn thread_attach{};ThreadDetachFn thread_detach{};IsVmThreadFn is_vm_thread{};
 DomainGetAssembliesFn domain_get_assemblies{};AssemblyGetImageFn assembly_get_image{};ImageGetNameFn image_get_name{};ImageGetClassCountFn image_get_class_count{};
 ImageGetClassFn image_get_class{};ClassGetNameFn class_get_name{};ClassGetNamespaceFn class_get_namespace{};};
using EmitFn=void(*)(void*,const char*);
void emit(EmitFn fn,void* user,const char* line){if(fn)fn(user,line);}
template<typename T>bool resolve(void* handle,const char* name,T& out){out=reinterpret_cast<T>(dlsym(handle,name));return out!=nullptr;}
bool resolve_api(void* handle,Api& a,EmitFn log,void* user){
 const bool checks[]={resolve(handle,"il2cpp_domain_get",a.domain_get),resolve(handle,"il2cpp_thread_current",a.thread_current),resolve(handle,"il2cpp_thread_attach",a.thread_attach),
 resolve(handle,"il2cpp_thread_detach",a.thread_detach),resolve(handle,"il2cpp_is_vm_thread",a.is_vm_thread),resolve(handle,"il2cpp_domain_get_assemblies",a.domain_get_assemblies),
 resolve(handle,"il2cpp_assembly_get_image",a.assembly_get_image),resolve(handle,"il2cpp_image_get_name",a.image_get_name),resolve(handle,"il2cpp_image_get_class_count",a.image_get_class_count),
 resolve(handle,"il2cpp_image_get_class",a.image_get_class),resolve(handle,"il2cpp_class_get_name",a.class_get_name),resolve(handle,"il2cpp_class_get_namespace",a.class_get_namespace)};
 const char* names[]={"il2cpp_domain_get","il2cpp_thread_current","il2cpp_thread_attach","il2cpp_thread_detach","il2cpp_is_vm_thread","il2cpp_domain_get_assemblies",
 "il2cpp_assembly_get_image","il2cpp_image_get_name","il2cpp_image_get_class_count","il2cpp_image_get_class","il2cpp_class_get_name","il2cpp_class_get_namespace"};
 bool all=true;for(std::size_t i=0;i<sizeof(checks)/sizeof(checks[0]);++i){char line[160];std::snprintf(line,sizeof(line),"API %s: %s",names[i],checks[i]?"available":"missing");emit(log,user,line);all=all&&checks[i];}return all;
}
constexpr const char* targets[]={"Nation","NationBase","War","BattleLogic","WarBorder","NationLogic","Map"};
constexpr std::size_t target_count=sizeof(targets)/sizeof(targets[0]);
int target_index(const char* ns,const char* name){if(!name||(ns&&ns[0]))return -1;for(std::size_t i=0;i<target_count;++i)if(std::strcmp(name,targets[i])==0)return static_cast<int>(i);return -1;}
}
extern "C" AOC_EXPORT int aoc_probe_run_v1(EmitFn log,void* user){
 void* handle=dlopen("libil2cpp.so",RTLD_NOW|RTLD_LOCAL);if(!handle){emit(log,user,"ERROR: dlopen(libil2cpp.so) failed; probe was not run.");return 10;}
 Api api{};if(!resolve_api(handle,api,log,user)){dlclose(handle);emit(log,user,"ERROR: required IL2CPP exports are incomplete.");return 11;}
 void* domain=api.domain_get();if(!domain){dlclose(handle);emit(log,user,"ERROR: IL2CPP domain is null; initialization may not be complete.");return 12;}
 void* thread=api.thread_current();bool attached=thread==nullptr;if(attached)thread=api.thread_attach(domain);
 if(!thread){dlclose(handle);emit(log,user,"ERROR: current thread could not attach to IL2CPP.");return 13;}
 int result=0;if(!api.is_vm_thread(thread)){result=14;emit(log,user,"ERROR: IL2CPP does not recognize the current thread.");}
 else{
  std::size_t count=0;const void** assemblies=api.domain_get_assemblies(domain,&count);
  if(!assemblies||count==0||count>4096){result=15;emit(log,user,"ERROR: invalid IL2CPP assembly array/count.");}
  else{
   char line[256];std::snprintf(line,sizeof(line),"ASSEMBLIES %zu",count);emit(log,user,line);bool found=false;
   unsigned int per_target[target_count]{};std::size_t image_count=0;
   for(std::size_t i=0;i<count;++i){if(!assemblies[i])continue;void* image=api.assembly_get_image(assemblies[i]);if(!image)continue;
    const char* image_name=api.image_get_name(image);if(!image_name||std::strcmp(image_name,"Assembly-CSharp.dll")!=0)continue;
    found=true;++image_count;std::size_t classes=api.image_get_class_count(image);if(classes>100000){result=16;break;}
    std::snprintf(line,sizeof(line),"IMAGE %s CLASSES %zu",image_name,classes);emit(log,user,line);
    for(std::size_t c=0;c<classes;++c){void* klass=api.image_get_class(image,c);if(!klass)continue;const char* name=api.class_get_name(klass);const char* ns=api.class_get_namespace(klass);
     int idx=target_index(ns,name);if(idx<0)continue;++per_target[static_cast<std::size_t>(idx)];
     std::snprintf(line,sizeof(line),"TARGET_FOUND %s.%s",(ns&&ns[0])?ns:"<global>",name);emit(log,user,line);}
   }
   if(!found){result=17;emit(log,user,"ERROR: Assembly-CSharp.dll not found in runtime domain.");}
   else if(result==0){if(image_count>1){std::snprintf(line,sizeof(line),"WARNING: duplicate Assembly-CSharp images %zu",image_count);emit(log,user,line);}
    unsigned int unique=0;for(std::size_t i=0;i<target_count;++i){if(per_target[i]==0){std::snprintf(line,sizeof(line),"TARGET_MISSING %s",targets[i]);emit(log,user,line);}
     else{++unique;if(per_target[i]>1){std::snprintf(line,sizeof(line),"TARGET_DUPLICATE %s COUNT %u",targets[i],per_target[i]);emit(log,user,line);}}}
    std::snprintf(line,sizeof(line),"TARGETS_FOUND %u/%zu",unique,target_count);emit(log,user,line);}
  }
 }
 if(attached)api.thread_detach(thread);dlclose(handle);return result;
}