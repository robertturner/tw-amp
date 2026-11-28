
/*
 *	Signal monitor: "signal present" and "music present" from the CS8416 format-detect
 *	register (0x0B), polled every 100 ms from the 1 ms tick while the amp is running or
 *	in standby (the CS8416 keeps running in standby, so a host can wake the amp on music).
 *
 *	Values: 1 = yes, 0 = no, -1 = unknown (analog input selected, or not being polled).
 *	  signal present: the CS8416 decodes a stream (PCM, IEC61937 or DTS bit set)
 *	  music present:  PCM and not digital silence (DGTL_SIL: >= 2047 identical samples)
 *	Debounced: signal changes after 300 ms; music turns on after 200 ms and off after 1.5 s
 *	of continuous silence (so gaps between tracks don't flap).
 */

#ifndef _H_SIGNAL_MON
#define _H_SIGNAL_MON

#include <stdint.h>

class SignalMon
{
public:
	SignalMon();

	// Call from the 1 ms tick (SysTick), after ampCtrl.Do()
	void Tick();

	// Forget the current state (e.g. after an input change)
	void Reset();

	inline int32_t SignalPresent() const { return signal_m; }
	inline int32_t MusicPresent() const { return music_m; }
	inline int32_t RawFormat() const { return raw_m; }

private:
	void update(volatile int32_t &state, int32_t seen, unsigned &count, unsigned onPolls, unsigned offPolls, uint16_t event);

	unsigned tick_m, signalCount_m, musicCount_m;
	volatile int32_t signal_m, music_m, raw_m;
};

extern SignalMon signalMon;

#endif // _H_SIGNAL_MON
