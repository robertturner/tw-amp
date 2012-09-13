
/*
 *	Param Manager for storing/reading non-volatile params.
 *	All params are 32 bit but can be accessed as lower
 *
 *	Needs to be able have default vals, single read/writes and crc checks
 *
 */

#ifndef _H_PARAM_MANAGER
#define _H_PARAM_MANAGER

#include <stdint.h>
#include <force_inline.h>
#include "firmware_updater.h"

class ParamManager
{
public:

	typedef void (*paramChangedHandler)(unsigned index, int32_t &val);

	static void initialise(unsigned numParams, const int32_t defaults[], const paramChangedHandler changedHandlers[]);

	static const uint32_t ParamsPageLoc = FirmwareManager::UserDataStart;
	static const uint32_t ParamsNumLoc = ParamsPageLoc;
	static const uint32_t ParamsCrcLoc = ParamsPageLoc + 4;
	static const uint32_t ParamsStartLoc = ParamsPageLoc + 8;

	static const unsigned MaxNumParams = (FirmwareManager::UserDataStart + FirmwareManager::UserDataLen - ParamsStartLoc) / 4; // each param takes up 4 bytes

	static inline bool getParam8(unsigned index, int8_t &val) 
	{ 
		int32_t v;
		bool res = getParam32(index, v);
		val = (int8_t)v;
		return res;
	}
	static inline bool getParam16(unsigned index, int16_t &val)
	{ 
		int32_t v;
		bool res = getParam32(index, v);
		val = (int16_t)v;
		return res;
	}
	static bool getParam32(unsigned index, int32_t &val);
	static inline bool getParam(unsigned index, int32_t &val) { return getParam32(index, val); }

	static inline bool setParam8(unsigned index, int8_t val) 
	{ 
		int32_t v = val;
		return setParam32(index, v);
	}
	static inline bool setParam16(unsigned index, int16_t val)
	{ 
		int32_t v = val;
		return setParam32(index, v);
	}
	static bool setParam32(unsigned index, int32_t val);
	static inline bool setParam(unsigned index, int32_t val) { return setParam32(index, val); }

	static bool poke(unsigned index);

	static bool isDefault(unsigned index, bool &val);

	static bool loadDefault(unsigned index);

	static inline uint32_t getExpectedCrc()
	{
		return *((volatile uint32_t*)ParamsCrcLoc);
	}

	static uint32_t getExpectedNum();

protected:

	static inline int32_t readRaw(unsigned index)
	{
		volatile int32_t *firstAddr = (volatile int32_t*)ParamsStartLoc;
		return *(firstAddr + index);
	}



	static bool loadDefaults();

	static const int32_t * defaults_m;
	static const paramChangedHandler * changedHandlers_m;
};

#endif // _H_PARAM_MANAGER
