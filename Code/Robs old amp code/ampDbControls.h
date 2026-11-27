
#ifndef _H_AMP_CONTROL
#define _H_AMP_CONTROL

#include <stdint.h>
#include <avr/io.h>
#include "database.h"

enum
{
	ampPowerOn = _BV(0),
	ampTas5518En = _BV(1),
	ampCs8416En = _BV(2),
	ampSaa2505En = _BV(3)
};
typedef uint8_t ampControls_t;

void ampInit(void);

// Warning following function may block thread
void ampControlSet(ampControls_t set, ampControls_t mask);

void ampRun(uint8_t run);

// Rest of functions are #defined as they access the database
#define fanSet(_val)						dbSetVal8(dbeFanSpeed, _val)
#define fanVal()							dbGetVal8(dbeFanSpeed)

#define ampVolumeSet(_channel, _val)		dbSetVal8((_channel) + dbeVolumeMaster, (_val))
#define ampVolume(_channel)					dbGetVal8((_channel) + dbeVolumeMaster)
#define ampBassSet(_channelPair, _val)		dbSetValSigned8((_channelPair) + (dbeBassChannels12 - 1), (_val))
#define ampTrebleSet(_channelPair, _val)	dbSetValSigned8((_channelPair) + (dbeTrebleChannels12 - 1), (_val))
#define ampSetInput(_input)					dbSetVal8(dbeInput, (_input))
#define ampInputMixer(_channel)				dbGetVal8((_channel) + dbeChannelSetting1)

#endif // _H_AMP_CONTROL
