

VECTORS_LEN_DEVICE = 32

LINKER_FLAGS += -mcpu=cortex-m0 

# Hardcode FreeRTOS defs inclusion
COMMON_FLAGS += -mcpu=cortex-m0 -DCORTEX_M0

CORTEX_VER = cm0

DEV_DIR = $(ARCH_CPU)/$(TARGET_DEV)

C_SOURCE += $(ARCH_CPU)/lib/memcmp.c $(ARCH_CPU)/lib/memset.c $(ARCH_CPU)/lib/memcpy.c \
	$(ARCH_CPU)/lib/strnlen.c $(ARCH_CPU)/lib/strncpy.c $(ARCH_CPU)/lib/strncmp.c \
	$(ARCH_CPU)/lib/itoa.c \
	$(ARCH_CPU)/lib/aeabi.c \
	$(ARCH_CPU)/crt0.c $(ARCH_CPU)/core_cm0.c $(ARCH_CPU)/dev_cm0.c $(ARCH_CPU)/fault_handlers.c

CXX_SOURCE += $(ARCH_CPU)/os_init.cpp

COMMON_FLAGS += -DVECTORS_LEN_DEVICE=$(VECTORS_LEN_DEVICE) -I$(ARCH_CPU) -I$(DEV_DIR)

include $(DEV_DIR)/files.mk

##### ARM_CMx Specific #####

LINKER_FLAGS += -T$(LDSCRIPT) -mthumb -mabi=aapcs -nodefaultlibs

PARTIAL_LINK_FLAGS += -mthumb -mabi=aapcs -nodefaultlibs

#LIBS += -lgcc -lc -lsupc++

COMMON_FLAGS += -Os -mthumb \
		-fsection-anchors -fomit-frame-pointer \
		-mno-long-calls -mfloat-abi=soft -mtp=soft -mabi=aapcs \
		-DUSE_PROCESS_STACK -fno-exceptions 

#-flto

CXXFLAGS += -fno-rtti
