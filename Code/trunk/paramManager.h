
/*
 *	Param Manager for storing/reading non-volatile params.
 *	All params are 32 bit but can be accessed as lower
 *
 *	Needs to be able have default vals, single read/writes and crc checks
 *
 *	Params live in a RAM copy. Changes are written to data flash only from
 *	thread mode by Service(), either on the next tick (SaveNow) or after the
 *	value has been left alone for DeferredSaveMs (SaveDeferred). Interrupt
 *	handlers never touch the flash controller for params.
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

	enum SaveMode
	{
		SaveNow,		// write flash on the next main-loop tick
		SaveDeferred	// write flash once no change has been made for DeferredSaveMs
	};

	static const unsigned DeferredSaveMs = 2000;

	static void initialise(unsigned numParams, const int32_t defaults[], const paramChangedHandler changedHandlers[]);

	// Call once per millisecond tick from thread mode (main loop). Performs any pending flash write.
	static void Service();

	static inline bool SavePending() { return saveCountdown_m != 0; }

	static const uint32_t ParamsPageLoc = FirmwareManager::UserDataStart;
	static const uint32_t ParamsNumLoc = ParamsPageLoc;
	static const uint32_t ParamsCrcLoc = ParamsPageLoc + 4;
	static const uint32_t ParamsStartLoc = ParamsPageLoc + 8;

	static const unsigned MaxNumParams = (FirmwareManager::UserDataStart + FirmwareManager::UserDataLen - ParamsStartLoc) / 4; // each param takes up 4 bytes

	// Size of the RAM copy, which also caps how many params this firmware uses
	static const unsigned MaxRamParams = 16;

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
	static bool setParam32(unsigned index, int32_t val, SaveMode mode = SaveNow);
	static inline bool setParam(unsigned index, int32_t val, SaveMode mode = SaveNow) { return setParam32(index, val, mode); }

	static bool poke(unsigned index);

	static bool isDefault(unsigned index, bool &val);

	static bool loadDefault(unsigned index);

	static inline uint32_t getExpectedCrc()
	{
		return *((volatile uint32_t*)ParamsCrcLoc);
	}

	// Number of params in use (0 before initialise)
	static uint32_t getExpectedNum();

protected:

	static inline int32_t readRaw(unsigned index)
	{
		volatile int32_t *firstAddr = (volatile int32_t*)ParamsStartLoc;
		return *(firstAddr + index);
	}

	static void scheduleSave(SaveMode mode);

	static const int32_t * defaults_m;
	static const paramChangedHandler * changedHandlers_m;
	static unsigned num_m;
	static int32_t ram_m[MaxRamParams];
	static volatile unsigned saveCountdown_m;
};

#endif // _H_PARAM_MANAGER
