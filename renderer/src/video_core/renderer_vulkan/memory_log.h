// SPDX-License-Identifier: GPL-2.0-or-later

#pragma once

#include "common/types.h"

/// DIAG-SGT-596: the memory in use before a crash. A thread of low priority reads it four times a second and keeps the
/// last minute; nothing is written until the graphics card is lost or something crashes. Then one line, and at log level
/// Info the minute before. The driver's own RAM is in the game's number: Windows counts it for the program as a whole.
/// SHADGT_MEMORY_LOG=0: off.
namespace Vulkan::MemoryLog {

/// Starts the thread (once).
void Start();

/// Video memory as the driver last gave it (PipelineCache::TrimUnusedPipelines asks anyway): never asked for here, where
/// it could wait for the driver.
void NoteVideo(u64 used_bytes, u64 budget_bytes);

/// DIAG-SGT-601: a compute job was left out because its shader is not built yet. Later work may use what it would have written.
void NoteSkippedJob(u64 program);

/// The game ends as it should: at log level Info, one line on the jobs left out.
void ReportEnd();

/// Writes what is kept, once per game. Allocates nothing and takes no lock: for use while the game crashes.
void Report(const char* what);

} // namespace Vulkan::MemoryLog
