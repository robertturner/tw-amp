

#include <firmware_updater.h>

int FirmwareManager::appWrAddr_s = -1;

#define poly 0xEDB88320uL

void FirmwareManager::crc32(uint32_t &crc, uint8_t data)
{
	crc = crc ^ data;            /* Fetch byte from memory, XOR into CRC */
	for (unsigned i = 0; i < 8; i++)             /* Prepare to rotate 8 bits */
	{
		if (crc & 1)                  /* b0 is set... */
			crc = (crc >> 1) ^ poly;    /* rotate and XOR with ZIP polynomic */
		else                          /* b0 is clear... */
			crc >>= 1;                  /* just rotate */
	}                             /* Loop for 8 bits */
}

union ISPCMD_t
{
	FMC_ISPCMD_T ispcmd;
	uint32_t u32ispcmd;
};


void FirmwareManager::startAppUpdate(uint32_t size, uint32_t crc32)
{
#if 1
	uint32_t ldSize = readWord(LDSizeLoc);
	uint32_t ldCrc = readWord(LDCrcLoc);

	// store size and CRC
	erasePage(FirmwareDetailsPageLoc);

	writeWord(AppSizeLoc, size);
	writeWord(AppCrcLoc, crc32);
	// Write back LD details as they were cleared during page erase
	writeWord(LDSizeLoc, ldSize);
	writeWord(LDCrcLoc, ldCrc);

	//enableLDUpdate(); // Only needed for LD rom update apparently...

	size += AppStartLoc;
	for (uint32_t i = AppStartLoc; i < size; i += PageSize)
	{
		erasePage(i);
	}

	// Set appWrAddr_s to App start
	appWrAddr_s = AppStartLoc;
#else
#warning FIX!
#endif
}

void FirmwareManager::startBootUpdate(uint32_t size, uint32_t crc32)
{
	//enableLDUpdate(true); // Only needed for LD rom update apparently...

	uint32_t appSize = readWord(AppSizeLoc);
	uint32_t appCrc = readWord(AppCrcLoc);

	// store size and CRC
	erasePage(FirmwareDetailsPageLoc);

	// Write back APP details as they were cleared during page erase
	writeWord(AppSizeLoc, appSize);
	writeWord(AppCrcLoc, appCrc);

	writeWord(LDSizeLoc, size);
	writeWord(LDCrcLoc, crc32);


	size += LDStartLoc;
	for (uint32_t i = LDStartLoc; i < size; i += PageSize)
	{
		erasePage(i);
	}

	// Set appWrAddr_s to App start
	appWrAddr_s = LDStartLoc;
}


uint32_t FirmwareManager::writeAppUpdate(unsigned *data, unsigned dataSize)
{
	// Disable ints?
	if (appWrAddr_s == -1)
		return 0xFFFFFFFF;
	
	uint32_t appLength = getAppSize();
	if (appLength == 0 || appLength == 0xFFFFFFFF)
	{
		// reset if it fails
		appWrAddr_s = -1;
		return 0xFFFFFFFF;
	}
	
	int endAddr = appWrAddr_s + dataSize;
	uint32_t startIdx = appWrAddr_s;
	for (; appWrAddr_s < endAddr; appWrAddr_s += 4)
	{
#if 0
		uint32_t d = bytesToWord(data);
		data += 4;
#else
		unsigned d = *data++;
#endif
		writeWord((uint32_t)appWrAddr_s, d);
	}
	//if (i != dataSize) dataSize was not word length!
	return startIdx;
}

uint32_t FirmwareManager::writeBootUpdate(unsigned *data, unsigned dataSize)
{
	// Disable ints?
	if (appWrAddr_s == -1)
		return 0xFFFFFFFF;
	
	uint32_t len = getBootSize();
	if (len == 0 || len == 0xFFFFFFFF)
	{
		// reset if it fails
		appWrAddr_s = -1;
		return 0xFFFFFFFF;
	}
	
	int endAddr = appWrAddr_s + dataSize;
	uint32_t startIdx = appWrAddr_s;
	for (; appWrAddr_s < endAddr; appWrAddr_s += 4)
	{
#if 0
		uint32_t d = bytesToWord(data);
		data += 4;
#else
		unsigned d = *data++;
#endif
		writeWord((uint32_t)appWrAddr_s, d);
	}
	//if (i != dataSize) dataSize was not word length!
	return startIdx;
}

uint32_t FirmwareManager::getCRC(uint32_t addr, uint32_t len)
{
	uint32_t crc = crc32init;
	for (unsigned end = addr + len; addr < end; addr += 4)
	{
		uint32_t c = readWord(addr);
		crc32(crc, (uint8_t*)&c, 4);
	}
	return crc;
}


static void runFmc(ISPCMD_t cmd, uint32_t addr)
{
	FMC->ISPADR = addr;
	FMC->u32ISPCMD = cmd.u32ispcmd;
	FMC->ISPTRG.ISPGO = 1;    
	__ISB();
	while (FMC->ISPTRG.ISPGO)
	{ }
}

// The ISPCMD_t unions below are zeroed first: only FCTRL/FCEN/FOEN are set, and the
// remaining (reserved) bits of FMC->ISPCMD must not get stack garbage. GCC 4.6
// happened to produce a clean constant; GCC 15 does a read-modify-write.
uint32_t FirmwareManager::readWord(uint32_t addr)
{
	ISPCMD_t cmd;
	cmd.u32ispcmd = 0;
	cmd.ispcmd.FCTRL = 0;
	cmd.ispcmd.FCEN = 0;
	cmd.ispcmd.FOEN = 0;
	runFmc(cmd, addr);
	return FMC->ISPDAT;
}


void FirmwareManager::writeWord(uint32_t addr, uint32_t dataWord)
{
	FMC->ISPDAT = dataWord;
	ISPCMD_t cmd;
	cmd.u32ispcmd = 0;
	cmd.ispcmd.FCTRL = 1;
	cmd.ispcmd.FCEN = 0;
	cmd.ispcmd.FOEN = 1;
	runFmc(cmd, addr);
}

void FirmwareManager::erasePage(uint32_t addr)
{
	ISPCMD_t cmd;
	cmd.u32ispcmd = 0;
	cmd.ispcmd.FCTRL = 2;
	cmd.ispcmd.FCEN = 0;
	cmd.ispcmd.FOEN = 1;
	runFmc(cmd, addr);
}

