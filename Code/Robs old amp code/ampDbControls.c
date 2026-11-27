
#include "ampDbControls.h"
#include "hardware.h"
#include "tas5518.h"
#include "cs8416.h"
#include "saa2505.h"
#include "task.h"
#include "dbEeprom.h"

#include "uart.h"
#define debug_putc(_c)


static void __inline__ ampFanSet(uint8_t val);
static dbUpdateResult_t updateEntryCallback(dbEntry_t entry, uint8_t val);

extern dbCallbackContainer_t displayAmpContainer;
dbCallbackContainer_t ampDbCallback = { updateEntryCallback, &displayAmpContainer };

void ampInit(void)
{

	TCCR1A |= _BV(WGM10) | _BV(COM1A1) | _BV(COM1A0);
	TCCR1B |= _BV(CS12) | _BV(WGM12);
	OCR1A = 0xFF;	
}

void ampControlSet(ampControls_t val, ampControls_t mask)
{
	uint8_t delay = 0;
	ampControls_t currently = dbGetVal8(dbeGlobalStatus);
	if (mask & ampPowerOn)
	{
		if (val & ampPowerOn)
		{
			PSU_ON();
			vTaskDelay(PSU_ON_DELAY);
		}
		else
			PSU_OFF();
	}
	if (mask & ampTas5518En)
	{
		if (val & ampTas5518En)
		{
			TAS5518_ENABLE();
			if (delay < TAS5518_RESET_DELAY)
				delay = TAS5518_RESET_DELAY;
		}
		else
			TAS5518_RESET();
	}
	if (mask & ampCs8416En)
	{
		if (val & ampCs8416En)
		{
			CS8416_ENABLE();
			if (delay < CS8416_RESET_DELAY)
				delay = CS8416_RESET_DELAY;
		}
		else
			CS8416_RESET();
	}
	if (mask & ampSaa2505En)
	{
		if (val & ampSaa2505En)
		{
			SAA2505_ENABLE();
			if (delay < SAA2505_RESET_DELAY)
				delay = SAA2505_RESET_DELAY;
		}
		else
			SAA2505_RESET();
	}
	// If there is a delay do it now
	if (delay > 0)
		vTaskDelay(delay);

	if ((mask & ampTas5518En) && (val & ampTas5518En))
		tas5518SetupParams();
	if ((mask & ampSaa2505En) && (val & ampSaa2505En))
		saa2505Init();

	dbSetVal8(dbeGlobalStatus, (currently & (mask ^ 0xFF)) | val);
}

void ampRun(uint8_t run)
{
	if (run == pdTRUE)
	{
		uint8_t restore, defaultVol, i;
		ampControlSet(ampPowerOn, ampPowerOn);	
		ampControlSet(ampCs8416En | ampSaa2505En, ampCs8416En | ampSaa2505En);
		ampControlSet(ampTas5518En, ampTas5518En);

													debug_putc(0x93);
		eepromRestoreDb(dbeInput);

													debug_putc(0x94);
		vTaskDelay(100);
		restore = dbGetVal8(dbe2RestoreVolumes);
													debug_putc(0x95);
		defaultVol = dbGetVal8(dbe2DefaultVolumes);

													debug_putc(0x91);
													debug_putc(restore);
													debug_putc(defaultVol);
													debug_putc(0x91);
		for (i = 0; i < 7; ++i)
		{
													debug_putc(0x92);
													debug_putc(i);
			if (_BV(i) & restore)
			{
													debug_putc(0x93);
				uint8_t val = eepromRestoreDb(dbeVolumeMaster + i);
													debug_putc(val);
			}
			else
				ampVolumeSet(i, defaultVol);
		}
													debug_putc(0x96);

		restore = dbGetVal8(dbe2RestoreTones);
		for (i = 0; i < 6; ++i)
		{
			if (_BV(i) & restore)
				eepromRestoreDb(dbeBassChannels12 + i);
			else
				dbSetValSigned8(dbeBassChannels12 + i, 0);

			// restore channels here too
			eepromRestoreDb(dbeChannelSetting1 + i);
		}
	}
	else
	{
		ampControlSet(0, ampTas5518En | ampCs8416En | ampSaa2505En);
		ampControlSet(0, ampPowerOn);
	}
}

dbUpdateResult_t updateEntryCallback(dbEntry_t entry, uint8_t val)
{
	if (entry == dbeFanSpeed)
		ampFanSet(val);
	else if (entry == dbeInput)
	{
		if (dbGetVal8(dbeGlobalStatus) & ampCs8416En)
			cs8416SetInput(val);
		else
			return dbUFailed;
	}
	else if (entry >= dbeVolumeMaster && entry <= dbeVolumeChannel6)
	{
		if (dbGetVal8(dbeGlobalStatus) & ampTas5518En)
			tas5518SetVolume(entry - dbeVolumeMaster, val);
		else
			return dbUFailed;
	}
	else if (entry >= dbeBassChannels12 && entry <= dbeBassChannels56)
	{
		if (dbGetVal8(dbeGlobalStatus) & ampTas5518En)
		{
			int8_t buff[3] = { dbGetValSigned8(dbeBassChannels12), 
				dbGetValSigned8(dbeBassChannels34), 
				dbGetValSigned8(dbeBassChannels56) };
			tas5518SetTone(buff, 1);
			//tas5518SetBass(buff);
		}
		else
			return dbUFailed;
	}
	else if (entry >= dbeTrebleChannels12 && entry <= dbeTrebleChannels56)
	{
		if (dbGetVal8(dbeGlobalStatus) & ampTas5518En)
		{
			int8_t buff[3] = { dbGetValSigned8(dbeTrebleChannels12), 
				dbGetValSigned8(dbeTrebleChannels34), 
				dbGetValSigned8(dbeTrebleChannels56) };
			tas5518SetTone(buff, 0);
			//tas5518SetTreble(buff);
		}
		else
			return dbUFailed;
	}
	else if (entry >= dbeChannelSetting1 && entry <= dbeChannelSetting6)
	{
		if (dbGetVal8(dbeGlobalStatus) & ampTas5518En)
			tas5518SetInputMixer(entry - dbeChannelSetting1, val);
		else
			return dbUFailed;
	}
	return dbUCompleted;
}


void __inline__ ampFanSet(uint8_t val)
{
	// temp hack until PWM
	/*if (val)
		//FAN_PORT |= _BV(FAN_PIN);
		PORTC |= _BV(4);
	else
		//FAN_PORT &= ~_BV(FAN_PIN);
		PORTC &= ~_BV(4);*/
	OCR1A = 0xFF - val;
}


