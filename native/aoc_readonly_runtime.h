#pragma once

#include <stddef.h>
#include <stdint.h>

#ifdef __cplusplus
extern "C" {
#endif

// Stable status values shared by the native host and the C# P/Invoke bridge.
enum AocReadonlyRuntimeStatus {
    AOC_RT_OK = 0,
    AOC_RT_NOT_INITIALIZED = 10,
    AOC_RT_DOMAIN_NOT_READY = 11,
    AOC_RT_THREAD_ATTACH_FAILED = 12,
    AOC_RT_NOT_VM_THREAD = 13,
    AOC_RT_UNITY_MAIN_THREAD_NOT_VERIFIED = 14,
    AOC_RT_INVALID_ARGUMENT = 20,
    AOC_RT_NULL_OBJECT = 21,
    AOC_RT_TYPE_MISMATCH = 22,
    AOC_RT_HANDLE_NOT_FOUND = 23,
    AOC_RT_FIELD_NOT_FOUND_OR_STATIC = 24,
    AOC_RT_STATIC_FIELD = 25,
    AOC_RT_FIELD_TYPE_MISMATCH = 26,
    AOC_RT_BUFFER_TOO_SMALL = 27,
    AOC_RT_UNSUPPORTED_COLLECTION_LAYOUT = 28,
    AOC_RT_OUTPUT_CAPACITY_TOO_SMALL = 29,
    AOC_RT_IL2CPP_API_MISSING = 30,
    AOC_RT_INTERNAL_ERROR = 31,
    AOC_RT_SCENE_QUERY_EXCEPTION = 32,
    AOC_RT_AMBIGUOUS_SCENE_OBJECT = 33
};

// Sidecar identity handshake. The managed plugin refuses unknown ABI revisions.
int aoc_rt_abi_version_v1(void);
const char* aoc_rt_build_id_v1(void);
int aoc_rt_preflight_il2cpp_v1(void); // dlopen + dlsym only; never calls IL2CPP API functions
int aoc_rt_initialize_v1(void* existing_il2cpp_handle);
int aoc_rt_mark_unity_main_thread_v1(void);
int aoc_rt_shutdown_v1(void);
int aoc_rt_capture_object_v1(void* borrowed_object, const char* expected_full_type_name, uint64_t* token_out);
int aoc_rt_find_unique_scene_object_v1(const char* expected_game_type, uint64_t* token_out);
int aoc_rt_release_handle_v1(uint64_t token);
int aoc_rt_get_class_name_v1(uint64_t token, char* buffer, size_t capacity, size_t* needed);
int aoc_rt_get_field_type_v1(uint64_t token, const char* field_name, char* buffer, size_t capacity, size_t* needed);
int aoc_rt_read_int32_field_v1(uint64_t token, const char* field_name, int32_t* value_out);
int aoc_rt_read_bool_field_v1(uint64_t token, const char* field_name, uint8_t* value_out);
int aoc_rt_read_string_field_v1(uint64_t token, const char* field_name, char* buffer, size_t capacity, size_t* needed);
int aoc_rt_read_object_field_v1(uint64_t token, const char* field_name, const char* expected_full_type_name, uint64_t* token_out);
int aoc_rt_read_static_object_field_v1(const char* owner_full_type_name, const char* field_name,
                                       const char* expected_full_type_name, uint64_t* token_out);
int aoc_rt_read_object_list_field_v1(uint64_t token, const char* field_name, const char* expected_element_type,
                                     uint64_t* output_tokens, size_t capacity, size_t* count_out);
int aoc_rt_read_int32_list_field_v1(uint64_t token, const char* field_name,
                                    int32_t* output_values, size_t capacity, size_t* count_out);
const char* aoc_rt_status_name_v1(int status);

#ifdef __cplusplus
}
#endif
