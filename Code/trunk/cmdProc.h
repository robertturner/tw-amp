
#include "bms_comms.h"


extern BmsSlave bmsNode0;

#define BMS_PROC_TX_BUFF_LEN	(640)

#define BMS_PROC_RX_BUFF_LEN	(640)

enum BmsCmds
{
	CMDS_GET_INCREMENTING_VAL = BmsProc::CMDS_RESET_ADDRESS + 0x10,
	CMDS_SET_INCREMENTING_VAL,
	CMDS_GET_USER_DATA,
	CMDS_GET_PARAM,
	CMDS_SET_PARAM,
	CMDS_GET_NUM_PARAMS,
	CMDS_GET_VAR,
	CMDS_GET_NUM_VARS,
	CMDS_I2C_TRANSFER,
	CMDS_CLEAR_ERRORS,
	CMDS_FORCE_IO,
	CMDS_FORCE_UI_EVENT,
	CMDS_UPDATE_EVENT
};

bool SendEvent(uint16_t event, int32_t val);

bool CheckEvents();
