
#ifndef _H_FIRMWARE_UPDATER
#define _H_FIRMWARE_UPDATER

#include <cmsis.h>
#include <force_inline.h>
#include <m051ctrl.h>
#include <stdint.h>

#define LDAppSharedRamLoc	 0x20000FFC

/* For some bizare reason bootloader has to read User Data via ISP */

class FirmwareManager
{

public:

	static const uint32_t PageSize = 512;

	static const uint32_t FirmwareDetailsPageLoc = 0x0001F000;
	static const uint32_t AppSizeLoc = 0x0001F000;
	static const uint32_t AppCrcLoc = 0x0001F004;
	static const uint32_t LDSizeLoc = 0x0001F008;
	static const uint32_t LDCrcLoc = 0x0001F00C;

	static const uint32_t UserDataStart = FirmwareDetailsPageLoc + PageSize;
	static const uint32_t UserDataLen = PageSize;

	typedef enum
	{
		BootStartedApp = 0x12349876,
		AppStartedBoot = 0x54326789
	} BootAppComms;

	struct firmwareBlock_t
	{
		uint32_t AppSizeLoc;
		uint32_t AppCrcLoc;
		uint32_t LDSizeLoc;
		uint32_t LDCrcLoc;
	};

	static const uint32_t AppStartLoc = 0x00000000;
	static const uint32_t AppMaxSize = 0xFFFF; // 64k
	static const uint32_t LDStartLoc = 0x00100000;
	static const uint32_t LDMaxSize = 4096;


	static void crc32(uint32_t &crc, uint8_t data);
	static inline void crc32(uint32_t &crc, uint8_t *data, unsigned len)
	{
		for (; len; len--)
		{
			crc32(crc, *data++);
		}
	}
	static const uint32_t crc32init = 0xFFFFFFFF;

	static void startAppUpdate(uint32_t appSize, uint32_t crc32);

	// Data size for write must be no bigger than page size
	static uint32_t writeAppUpdate(unsigned *data, unsigned dataSize);

	static void startBootUpdate(uint32_t bootSize, uint32_t crc32);

	// Data size for write must be no bigger than page size
	static uint32_t writeBootUpdate(unsigned *data, unsigned dataSize);

	static inline bool didAppStartBoot()
	{
		return *((volatile unsigned *)LDAppSharedRamLoc) == AppStartedBoot;
	}

	static inline bool didBootStartApp()
	{
		return *((volatile unsigned *)LDAppSharedRamLoc) == BootStartedApp;
	}

	static inline void clearBootAppStart()
	{
		*((volatile unsigned *)LDAppSharedRamLoc) = 0;
	}
	

	// If this returns then it failed, probably due to no or corrupt app
	static inline void runApp()
	{
		*((volatile unsigned *)LDAppSharedRamLoc) = BootStartedApp;
		FMC->ISPCON.BS = 0;
		// Run (won't return)
		//FMC->ISPCON.SWRST = 1;
		SYS->IPRSTC1.CPU_RST = 1;
	}

	static inline void runBoot()
	{
		*((volatile unsigned *)LDAppSharedRamLoc) = AppStartedBoot;
		FMC->ISPCON.BS = 1;
		// Run (won't return)
		//FMC->ISPCON.SWRST = 1;
		SYS->IPRSTC1.CPU_RST = 1;
	}

	static uint32_t getCRC(uint32_t startAddr, uint32_t len);

	static inline uint32_t getAppCRC(uint32_t appLength)
	{
		if (appLength > AppMaxSize)
			return 0;
		return getCRC(AppStartLoc, appLength);
	}

	static inline bool checkAppCRC()
	{
		uint32_t appLen = getAppSize();
		return (appLen > 0) && (getExpectedAppCRC() == getAppCRC(appLen));
	}

	static inline uint32_t getAppSize()
	{
		return readWord(AppSizeLoc);
		//return *((uint32_t*)AppSizeLoc);
	}

	static inline uint32_t getExpectedAppCRC()
	{
		return readWord(AppCrcLoc);
		//return *((uint32_t*)AppCrcLoc);
	}

	static uint32_t inline getBootCRC(uint32_t bootLength)
	{
		if (bootLength > LDMaxSize)
			return 0;
		return getCRC(LDStartLoc, bootLength);
	}

	static inline bool checkBootCRC()
	{
		uint32_t bootLen = getBootSize();
		return (bootLen > 0) && (getExpectedBootCRC() == getBootCRC(bootLen));
	}

	static inline uint32_t getSize(bool app) FORCE_INLINE
	{
		return readWord(app ? AppSizeLoc : LDSizeLoc);
		//return *((uint32_t*)(app ? AppSizeLoc : LDSizeLoc));
	}

	static inline uint32_t getExpectedCRC(bool app) FORCE_INLINE
	{
		return readWord(app ? AppCrcLoc : LDCrcLoc);
		//return *((uint32_t*)(app ? AppCrcLoc : LDCrcLoc));
	}

	static inline uint32_t getExpectedCRCDirect(bool app) FORCE_INLINE
	{
		//return readWord(app ? AppCrcLoc : LDCrcLoc);
		return *((uint32_t*)(app ? AppCrcLoc : LDCrcLoc));
	}

	static inline uint32_t getBootSize()
	{
		return readWord(LDSizeLoc);
		//return *((uint32_t*)LDSizeLoc);
	}

	static inline uint32_t getExpectedBootCRC()
	{
		return readWord(LDCrcLoc);
		//return *((uint32_t*)LDCrcLoc);
	}

	static inline bool didAppBoot() FORCE_INLINE { return FMC->ISPCON.BS ? false : true; }

	static inline void enableLDUpdate(bool enable) FORCE_INLINE
	{
		FMC->ISPCON.LDUEN = enable ? 1 : 0;
	}

	static inline void enableISP(bool enable) FORCE_INLINE
	{
		SYSCLK->AHBCLK.ISP_EN = enable ? 1 : 0;
		FMC->ISPCON.ISPEN = enable ? 1 : 0;
	}

	static void writeWord(uint32_t addr, uint32_t dataWord);
	static void erasePage(uint32_t pageAddr);
	static uint32_t readWord(uint32_t addr);

protected:

	static inline void enableConfigUpdate() FORCE_INLINE
	{
		FMC->ISPCON.CFGUEN = 1;
	}

	struct CONFIG0_t
	{
		uint32_t RESERVE0:1;
		uint32_t LOCK:1;
		uint32_t RESERVE1:5;
		uint32_t CBS:1;
		uint32_t RESERVE2:12;
		uint32_t CBORST:1;
		uint32_t CBOV:2;
		uint32_t CBODEN:1;
		uint32_t CFOSC:3;
		uint32_t RESERVE3:1;
		uint32_t CKF:1;
	};

	static int appWrAddr_s;

};

#endif // _H_FIRMWARE_UPDATER
