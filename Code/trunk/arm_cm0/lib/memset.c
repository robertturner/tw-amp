
#include <string.h>

void * memset(void *DST0, int C, size_t LENGTH)
{
	char* DST = (char*)DST0;
	unsigned char C_BYTE = C;

	const char* DST_end = DST + LENGTH;
	while (DST < DST_end) 
	{
		*DST = C_BYTE;
		DST++;
	}

	return DST0;
}