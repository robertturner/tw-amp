

#ifndef _H_AMPCTRL
#define _H_AMPCTRL

#include <stdint.h>
#include "stateMach.h"
#include "gpio.h"

// Outputs
extern Gpio ampReset, ampPdn, anPdn, inSel, pbtl;
// Inputs
extern Gpio fault, clip, otw;

#define AMP_RESET_ON()	ampReset = 0
#define AMP_RESET_OFF()	ampReset = 1
#define AMP_PDN_ON()	ampPdn = 0
#define AMP_PDN_OFF()	ampPdn = 1
#define AN_PDN_ON()		anPdn = 0
#define AN_PDN_OFF()	anPdn = 1

enum InputSrc
{
	InputSrcSpdif0 = 0,
	InputSrcSpdif1,
	InputSrcSpdif2,
	InputSrcAnalog
};

namespace AmpStates
{
	enum States
	{
		Init,
		Start,
		Run,
		CommError,
		SoftError,
		Standby		// B5: amp powered down by command 0x20; not persisted (power-on is always active)
	};
}

extern "C" void ampCtrlParamUpdater(unsigned index, int32_t &val);

class AmpCtrl : public FSM<AmpStates::States>
{
public:

	enum ErrorTypes
	{
		ErrorNone = 0,
		ErrorSoft,
		ErrorComm
	};

	enum FeedbackUpdates
	{
		UpdateInput = 0,
		UpdateVol,
		UpdateBass,
		UpdateTreble,
		UpdateSignal,	// signal present changed (see signalMon.h)
		UpdateMusic		// music present changed
	};

	AmpCtrl()
		: FSM(AmpStates::Init), Feedbacks(0), err_m(ErrorNone), softErrCnt_m(0), commsErrCnt_m(0), standbyReq_m(false)
	{ }

	// Request standby (true) or normal operation (false). Acted on by the state machine on its next tick.
	inline void SetStandby(bool standby) { standbyReq_m = standby; }
	inline bool StandbyRequested() { return standbyReq_m; }

	inline void SetErr(ErrorTypes err) { err_m = err; }
	inline void ClearErr() { softErrCnt_m = 0; commsErrCnt_m = 0; }
	inline unsigned NumSoftErr() { return softErrCnt_m; }
	inline unsigned NumCommsErr() { return commsErrCnt_m; }

	// Event subscription mask: bit n = FeedbackUpdates n (a plain integer, since masks are not enumerators)
	uint16_t Feedbacks;

protected:
	virtual void Action(AmpStates::States state, bool entering);
private:
	ErrorTypes err_m;
	unsigned softErrCnt_m, commsErrCnt_m;
	volatile bool standbyReq_m;
};

extern AmpCtrl ampCtrl;


#endif // _H_AMPCTRL
