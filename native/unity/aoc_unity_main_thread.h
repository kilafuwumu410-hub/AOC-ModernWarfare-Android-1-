#pragma once
#include <stdint.h>
#if defined(__GNUC__)
#define AOC_UNITY_API __attribute__((visibility("default")))
#else
#define AOC_UNITY_API
#endif
#ifdef __cplusplus
extern "C" {
#endif
typedef void (*AocUnityTaskFn)(void* user);
enum AocUnityDispatchStatus {
 AOC_UNITY_DISPATCH_OK=0, AOC_UNITY_DISPATCH_INVALID_ARGUMENT=20,
 AOC_UNITY_DISPATCH_NOT_BOUND=21, AOC_UNITY_DISPATCH_WRONG_THREAD=22,
 AOC_UNITY_DISPATCH_QUEUE_FULL=23
};
AOC_UNITY_API int aoc_unity_main_thread_bind_v1(void);
AOC_UNITY_API int aoc_unity_main_thread_is_current_v1(void);
AOC_UNITY_API int aoc_unity_main_thread_post_v1(AocUnityTaskFn task,void* user);
AOC_UNITY_API int32_t aoc_unity_main_thread_pump_v1(uint32_t max_tasks);
AOC_UNITY_API void aoc_unity_main_thread_reset_v1(void);
AOC_UNITY_API uint32_t aoc_unity_main_thread_pending_v1(void);
#ifdef __cplusplus
}
#endif