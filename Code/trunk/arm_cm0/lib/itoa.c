
#include <stdlib.h>
#include <errno.h>

#if 0
char *ultoax(unsigned long value, char *buf)
{
	char tmp[8 + 1], *p1 = tmp, *p2;

	do
	{
		unsigned rem = value % 16;
		*p1++ = (rem <= 9) ? ('0' + rem) : ('a' + rem - 10);
	} while (value /= 16);

	for (p2 = buf; p1 != tmp; *p2++ = *--p1)
	{ }
	*p2 = '\0';
	return buf;
}

char *ultoai(unsigned long value, char *buf)
{
	char tmp[10 + 1], *p1 = tmp, *p2;

	do
	{
		unsigned rem = value % 10;
		*p1++ = '0' + rem;
	} while (value /= 10);

	for (p2 = buf; p1 != tmp; *p2++ = *--p1)
	{ }
	*p2 = '\0';
	return buf;
}
#endif

#if 1
char *ultoa(unsigned long int value, char *buf, unsigned radix) 
{
	char tmp[32 + 1];		/* Lowest radix is 2, so 32-bits plus a null */
	char *p1 = tmp, *p2;

	#if 0
		if (radix < 2 || radix > 36) 
		{
			errno = EINVAL;
			return 0;
		}
	#endif

	do 
	{
		unsigned quot = value / radix, rem = value % radix;
		*p1++ = (rem <= 9) ? ('0' + rem) : ('a' + rem - 10);
		value = quot;
	} 
	while (value);

	for (p2 = buf; p1 != tmp; *p2++ = *--p1)
	{ }
	*p2 = '\0';
	return buf;
}
#else

char *ulltoa(_uint64 value, char *buf, int radix) 
{
	char			tmp[64 + 1];		/* Lowest radix is 2, so 64-bits plus a null */
	char			*p1 = tmp, *p2;
	static const char FIXCONST xlat[] = "0123456789abcdefghijklmnopqrstuvwxyz";

	if(radix < 2 || radix > 36) {
		errno = EINVAL;
		return 0;
	}

	do {
		*p1++ = xlat[value % (unsigned)radix];
	} while((value /= (unsigned)radix));

	for(p2 = buf; p1 != tmp; *p2++ = *--p1) {
		/* nothing to do */
	}
	*p2 = '\0';

	return buf;
}

char *ultoa(unsigned long int value, char *buf, int radix) 
{
	return ulltoa(value, buf, radix);
}
#endif

/* int, not long: matches newlib's prototype (same 32-bit type on Cortex-M0) */
char *itoa(int value, char *buf, int radix)
{
	char *save = buf;
	if (radix == 10 && value < 0) 
	{
		*buf++ = '-';
		value = -value;
	}
	return ultoa(value, buf, radix) ? save : 0;
}
