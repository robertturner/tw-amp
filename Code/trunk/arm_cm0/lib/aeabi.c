

int __aeabi_atexit(void *arg, void (*func) (void *), void *d)
{
	(void)arg; (void)func; (void)d;
	return 1;
}

void sys_fault(void);

// Could use an alias here for all simple { } function stubs
void __cxa_pure_virtual(void) 
{
	sys_fault();
}

