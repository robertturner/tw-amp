
#include "signalMon.h"
#include "ampCtrl.h"
#include "params.h"
#include "cmdProc.h"
#include "cs8416.h"
#include <cmsis.h>

static const unsigned PollMs = 100;
static const unsigned SignalPolls = 3;		// 300 ms either way
static const unsigned MusicOnPolls = 2;		// 200 ms
static const unsigned MusicOffPolls = 15;	// 1.5 s

SignalMon::SignalMon()
	: tick_m(0), signalCount_m(0), musicCount_m(0), signal_m(-1), music_m(-1), raw_m(-1)
{ }

void SignalMon::Reset()
{
	signalCount_m = musicCount_m = 0;
	// Values stay until the next poll decides, so a host doesn't see a spurious change
}

void SignalMon::update(volatile int32_t &state, int32_t seen, unsigned &count, unsigned onPolls, unsigned offPolls, uint16_t event)
{
	if (seen == state)
	{
		count = 0;
		return;
	}
	unsigned need = (seen < 0 || state < 0) ? 1 : (seen ? onPolls : offPolls);
	if (++count < need)
		return;
	count = 0;
	state = seen;
	if (ampCtrl.Feedbacks & _BV(event))
		SendEvent(event, seen);
}

void SignalMon::Tick()
{
	if (++tick_m < PollMs)
		return;
	tick_m = 0;

	AmpStates::States st = ampCtrl.CurrentState();
	int32_t input;
	bool polling = (st == AmpStates::Run || st == AmpStates::Standby) &&
		ParamManager::getParam(INPUT_SRC, input) && input != InputSrcAnalog;

	int32_t seenSignal = -1, seenMusic = -1, raw = -1;
	if (polling)
	{
		uint8_t fmt;
		// A command arriving on either UART may start its own I2C transfer from the
		// (higher priority) UART interrupt; keep them out for this ~0.5 ms read.
		NVIC_DisableIRQ(UART0_IRQn);
		NVIC_DisableIRQ(UART1_IRQn);
		I2Cdrv::Status r = Cs8416::ReadFormat(fmt);
		NVIC_EnableIRQ(UART1_IRQn);
		NVIC_EnableIRQ(UART0_IRQn);
		if (r == I2Cdrv::NotRunning)
		{
			raw = fmt;
			seenSignal = Cs8416::IsStream(fmt) ? 1 : 0;
			seenMusic = Cs8416::IsMusic(fmt) ? 1 : 0;
		}
		else
		{
			I2Cdrv::ClearStatus(); // report unknown; AmpCtrl's own error handling is unaffected
		}
	}
	raw_m = raw;
	update(signal_m, seenSignal, signalCount_m, SignalPolls, SignalPolls, (uint16_t)AmpCtrl::UpdateSignal);
	update(music_m, seenMusic, musicCount_m, MusicOnPolls, MusicOffPolls, (uint16_t)AmpCtrl::UpdateMusic);
}

SignalMon signalMon;
