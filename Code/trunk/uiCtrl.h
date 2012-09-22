
#ifndef _H_UI_CTRL
#define _H_UI_CTRL

#include <stdint.h>
#include "stateMach.h"
#include "force_inline.h"

namespace UIStates
{
	enum States
	{
		Init,
		Normal,
		BassUpdate,
		TrebleUpdate,
		SoftError
	};
}

namespace UIEvents
{
	enum Events
	{
		VolUpdate = 0x1,
		BassUpdate = 0x2,
		TrebleUpdate = 0x4,
		ButtonPress = 0x8,
		EncFwd = 0x10,
		EncBack = 0x20,
	};
}

extern "C" void uiCtrlParamUpdater(unsigned index, int32_t &val);

class UICtrl : public FSM<UIStates::States>
{
public:

	enum ErrorTypes
	{
		ErrorNone = 0,
		ErrorSoft,
		ErrorComm
	};

	UICtrl()
		: FSM(UIStates::Init), pendingEvents_m((UIEvents::Events)0)
	{ }

	inline void Reset() FORCE_INLINE { NewState(UIStates::Init); }
	
	inline void Event(UIEvents::Events event) FORCE_INLINE
	{
		pendingEvents_m = (UIEvents::Events)(event | pendingEvents_m);
	}

	inline UIEvents::Events EventsPending() FORCE_INLINE { return pendingEvents_m; }

protected:
	virtual void Action(UIStates::States state, bool entering);

	inline bool RunPending(UIEvents::Events e) FORCE_INLINE
	{
		if (e & pendingEvents_m)
		{
			pendingEvents_m = (UIEvents::Events)(pendingEvents_m & ~e);
			return true;
		}
		return false;
	}

	inline bool EventsPending(UIEvents::Events e) FORCE_INLINE { return !!(pendingEvents_m & e); }
	inline bool EventsPending(int e) FORCE_INLINE { return !!(pendingEvents_m & e); }
	inline void ClearEvents();

	void CheckIO();

	UIEvents::Events pendingEvents_m;
private:
};

extern UICtrl uiCtrl;

#endif // _H_UI_CTRL
