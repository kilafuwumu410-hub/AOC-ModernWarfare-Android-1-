cmake_minimum_required(VERSION 3.22)
project(aoc_modern_warfare_android LANGUAGES CXX)

if(NOT ANDROID)
  message(FATAL_ERROR "Configure with the Android NDK toolchain; Android ARM64 targets are NDK-only.")
endif()
if(NOT ANDROID_ABI STREQUAL "arm64-v8a")
  message(FATAL_ERROR "The inspected target APK is ARM64; use ANDROID_ABI=arm64-v8a.")
endif()

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

add_library(aoc_il2cpp_probe SHARED ../aoc_il2cpp_probe.cpp)
target_compile_options(aoc_il2cpp_probe PRIVATE -Wall -Wextra -Wpedantic -Werror -fvisibility=hidden)
target_link_options(aoc_il2cpp_probe PRIVATE "-Wl,-z,max-page-size=16384" "-Wl,-z,common-page-size=16384" "-Wl,-z,relro" "-Wl,-z,now")
target_link_libraries(aoc_il2cpp_probe PRIVATE dl)
set_target_properties(aoc_il2cpp_probe PROPERTIES OUTPUT_NAME "aoc_il2cpp_probe")

add_library(aoc_readonly_runtime SHARED ../aoc_readonly_runtime.cpp)
target_compile_options(aoc_readonly_runtime PRIVATE -Wall -Wextra -Wpedantic -Werror -fvisibility=hidden)
target_link_options(aoc_readonly_runtime PRIVATE
  "-Wl,-z,max-page-size=16384"
  "-Wl,-z,common-page-size=16384"
  "-Wl,-z,relro"
  "-Wl,-z,now")
target_link_libraries(aoc_readonly_runtime PRIVATE dl)
set_target_properties(aoc_readonly_runtime PROPERTIES OUTPUT_NAME "aoc_readonly_runtime")

add_library(aoc_unity_main_thread SHARED ../unity/aoc_unity_main_thread.cpp)
target_compile_options(aoc_unity_main_thread PRIVATE -Wall -Wextra -Wpedantic -Werror -fvisibility=hidden)
target_link_options(aoc_unity_main_thread PRIVATE "-Wl,-z,max-page-size=16384" "-Wl,-z,common-page-size=16384" "-Wl,-z,relro" "-Wl,-z,now")
target_link_libraries(aoc_unity_main_thread PRIVATE log)
set_target_properties(aoc_unity_main_thread PROPERTIES OUTPUT_NAME "aoc_unity_main_thread")

# This no-root build intentionally excludes the optional Magisk/Zygisk loader.
# The BepInEx HostProbe loads the sidecar directly from its plugin directory.
