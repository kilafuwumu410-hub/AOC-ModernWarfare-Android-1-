#include "aoc_unity_main_thread.h"
#include <deque>
#include <mutex>
#include <thread>
namespace {
constexpr size_t kMaxQueuedTasks=1024;
struct Task { AocUnityTaskFn fn; void* user; };
std::mutex g_mutex;
std::deque<Task> g_queue;
std::thread::id g_main_thread;
bool g_bound=false;
}
extern "C" int aoc_unity_main_thread_bind_v1(void) {
 std::lock_guard<std::mutex> lock(g_mutex);const auto current=std::this_thread::get_id();
 if(g_bound&&g_main_thread!=current)return AOC_UNITY_DISPATCH_WRONG_THREAD;
 g_main_thread=current;g_bound=true;return AOC_UNITY_DISPATCH_OK;
}
extern "C" int aoc_unity_main_thread_is_current_v1(void) {
 std::lock_guard<std::mutex> lock(g_mutex);return g_bound&&g_main_thread==std::this_thread::get_id()?1:0;
}
extern "C" int aoc_unity_main_thread_post_v1(AocUnityTaskFn task,void* user) {
 if(!task)return AOC_UNITY_DISPATCH_INVALID_ARGUMENT;
 std::lock_guard<std::mutex> lock(g_mutex);if(!g_bound)return AOC_UNITY_DISPATCH_NOT_BOUND;
 if(g_queue.size()>=kMaxQueuedTasks)return AOC_UNITY_DISPATCH_QUEUE_FULL;
 g_queue.push_back(Task{task,user});return AOC_UNITY_DISPATCH_OK;
}
extern "C" int32_t aoc_unity_main_thread_pump_v1(uint32_t max_tasks) {
 {std::lock_guard<std::mutex> lock(g_mutex);if(!g_bound)return -AOC_UNITY_DISPATCH_NOT_BOUND;
  if(g_main_thread!=std::this_thread::get_id())return -AOC_UNITY_DISPATCH_WRONG_THREAD;}
 uint32_t executed=0;
 while(max_tasks==0||executed<max_tasks){Task task{};
  {std::lock_guard<std::mutex> lock(g_mutex);if(g_queue.empty())break;task=g_queue.front();g_queue.pop_front();}
  task.fn(task.user);++executed;
 }
 return static_cast<int32_t>(executed);
}
extern "C" void aoc_unity_main_thread_reset_v1(void) {
 std::lock_guard<std::mutex> lock(g_mutex);g_queue.clear();g_main_thread=std::thread::id{};g_bound=false;
}
extern "C" uint32_t aoc_unity_main_thread_pending_v1(void) {
 std::lock_guard<std::mutex> lock(g_mutex);return static_cast<uint32_t>(g_queue.size());
}