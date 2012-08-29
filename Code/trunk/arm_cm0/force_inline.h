

#ifndef FORCE_INLINE

#if defined(WIN32)
#define FORCE_INLINE
#else
#define FORCE_INLINE	__attribute__((always_inline))
#endif

#endif // FORCE_INLINE
