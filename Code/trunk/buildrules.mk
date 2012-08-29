
ifdef DEBUG
	COMMON_FLAGS += -DDEBUG
endif

ifndef OUTPUT_DIR
	OUTPUT_DIR = $(error OUTPUT_DIR was not defined)
endif
ifndef OBJS_DIR
	OBJS_DIR = $(error OBJS_DIR was not defined)
endif


C_OBJS     = $(patsubst %.c,$(OBJS_DIR)/%.o, $(C_SOURCE))
CXX_OBJS   = $(patsubst %.cpp,$(OBJS_DIR)/%.o, $(CXX_SOURCE))
ASM_OBJS   = $(patsubst %.s,$(OBJS_DIR)/%.o, $(ASM_SOURCE))

OBJS      += $(C_OBJS) $(CXX_OBJS) $(ASM_OBJS)

##### CHECK IF THESE CORRESPOND TO AVR. Check LIBS, ASM_FLAGS etc #####

COMMON_FLAGS += \
		-g -Wall -Wextra -Wpointer-arith -Wcast-align \
		-Wswitch -Wreturn-type -Wshadow -Wunused -Wstrict-aliasing \
		-ffunction-sections -fdata-sections \
		-fstrict-aliasing \
		-Winline -finline-limit=10000

CFLAGS += $(COMMON_FLAGS) \
		-Wimplicit -std=gnu99

CXXFLAGS += $(COMMON_FLAGS) \
		-nostdinc++ \
		-fno-enforce-eh-specs \
		-fno-use-cxa-get-exception-ptr \
		-fno-stack-protector

ASM_FLAGS = $(error ASM_FLAGS NOT DONE YET)


LINKER_FLAGS += -static -Wl,--gc-sections
ifdef MAPFILE
	LINKER_FLAGS += -Wl,-Map=$(MAPFILE)
endif

#LIBS += -Wl,--start-group -lgcc -lc -lm -lsupc++ -Wl,--end-group
LIBS += -lm -lgcc

%.lss : %.elf
	@echo "  [Dumping extended listing  ] $@"
	@$(OBJDUMP) -h -S $< > $@

%.bin : %.elf
	@echo "  [Converting to binary      ] $@"
	@$(OBJCOPY) $< -O binary $@

%.hex : %.elf
	@echo "  [Converting to Intel hex   ] $@"
	@$(OBJCOPY) $< -O ihex $@

$(ELFFILE) : $(OBJS) $(OS_OBJS) $(LDSCRIPT) $(ELF_DEPS)
	@echo "  [Linking...                ] $@"
	@$(CC) $(LINKER_FLAGS) $(OBJS) $(OS_OBJS) -Wl,--start-group $(LIBS) -Wl,--end-group -o $@


# User code:
$(C_OBJS) : $(OBJS_DIR)/%.o : %.c $(OBJS_DIR)/exists
	@echo "  [Compiling user  (C)       ] $<"
	@$(CC) -c $(CFLAGS) $< -o $@

$(CXX_OBJS) : $(OBJS_DIR)/%.o : %.cpp $(OBJS_DIR)/exists
	@echo "  [Compiling user (C++)      ] $<"
	@$(CPPC) -c $(CXXFLAGS) $< -o $@

$(ASM_OBJS) : $(OBJS_DIR)/%.o : %.s $(OBJS_DIR)/exists
	@echo "  [Assembling user (asm)     ] $<"
	@$(CC) -c $(ASM_FLAGS) $< -o $@



# This target ensures the temporary build product directories exist
$(OBJS_DIR)/exists:
	@mkdir -p $(OBJS_DIR)
	@mkdir -p $(dir $(OBJS))
	@mkdir -p $(OUTPUT_DIR)
	@touch $(OBJS_DIR)/exists

$(DISASMFILE) : $(ELFFILE)
	@echo "  [Disassembling binary      ] $@"
	@$(OBJDUMP) -d $< > $@


#------------------------------------------------------------------------------
# Dependency Management (run make dep to generate, otherwise ignored)

DEPS_C		= $(patsubst %.c,$(OBJS_DIR)/%.d, $(C_SOURCE))
DEPS_CXX	= $(patsubst %.cpp,$(OBJS_DIR)/%.d, $(CXX_SOURCE))

dep : $(OBJS_DIR)/exists $(DEPS_C) $(DEPS_CXX)

$(DEPS_C) : $(OBJS_DIR)/%.d : %.c $(OBJS_DIR)/exists
	@echo "  [Finding c dependencies    ] $<"
	@$(CC) -MM $(CFLAGS) -MT $(patsubst %.c,$(OBJS_DIR)/%.o, $<) $< -MF $@

$(DEPS_CXX) : $(OBJS_DIR)/%.d : %.cpp $(OBJS_DIR)/exists
	@echo "  [Finding cpp dependencies  ] $<"
	@$(CPPC) -MM $(CXXFLAGS) -MT $(patsubst %.cpp,$(OBJS_DIR)/%.o, $<) $< -MF $@


-include $(shell find . -name "*.d")

sizeelf: $(ELFFILE)
	@echo
	@echo "  [Elf size:"
	@$(SIZE) -A $<

sizehex: $(IHEXFILE)
	@echo "  [Hex size:"
	@$(SIZE) --target=ihex $<
	

.PHONY: dep sizeelf sizehex

