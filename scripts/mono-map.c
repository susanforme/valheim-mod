#define _GNU_SOURCE
#include <sys/mman.h>
#include <stdint.h>

// Some arm64 emulators ignore x86-64 MAP_32BIT. Give Mono's code pages
// low address hints. Never force or replace an existing mapping.
void *mmap(void *addr, size_t length, int prot, int flags, int fd, off_t offset) {
    static uintptr_t hint = 0x20000000;
    if ((flags & MAP_32BIT) && !(flags & MAP_FIXED)) {
        uintptr_t next = __atomic_fetch_add(&hint, (length + 4095) & ~(size_t)4095, __ATOMIC_RELAXED);
        if (next < 0x80000000) addr = (void *)next;
    }
    return mmap64(addr, length, prot, flags, fd, offset);
}
