// Native Windows GUI builder; compiles the adjacent C# source with Windows .NET Framework.
typedef unsigned short W; typedef unsigned long D; typedef int B; typedef void* H; typedef unsigned short U;
#define I __declspec(dllimport)
#define WSTR(s) ((const W*)L##s)
typedef struct { D nLength; void* lpSecurityDescriptor; B bInheritHandle; } SA;
typedef struct { D cb; W *lpReserved,*lpDesktop,*lpTitle; D dwX,dwY,dwXSize,dwYSize,dwXCountChars,dwYCountChars,dwFillAttribute,dwFlags; U wShowWindow,cbReserved2; unsigned char *lpReserved2; H hStdInput,hStdOutput,hStdError; } SI;
typedef struct { H hProcess,hThread; D dwProcessId,dwThreadId; } PI;
I D GetModuleFileNameW(H,W*,D); I D GetWindowsDirectoryW(W*,D); I D GetFileAttributesW(const W*); I H CreateFileW(const W*,D,D,SA*,D,D,H); I B CreateProcessW(const W*,W*,void*,void*,B,D,void*,const W*,SI*,PI*); I D WaitForSingleObject(H,D); I B GetExitCodeProcess(H,D*); I B CloseHandle(H); I void ExitProcess(D); I int MessageBoxW(H,const W*,const W*,D);
static W folder[32768],win[32768],compiler[32768],source[32768],out[32768],logfile[32768],cmd[32768];
static unsigned len(const W*s){unsigned i=0;while(s[i])++i;return i;}
static void append(W*d,const W*s){unsigned i=len(d);while(*s && i<32767)d[i++]=*s++;d[i]=0;}
static void copy(W*d,const W*s){d[0]=0;append(d,s);}
static void quote(W*d,const W*s){append(d,WSTR("\""));append(d,s);append(d,WSTR("\""));}
static void zero(void*p,unsigned n){volatile unsigned char*q=p;while(n--)*q++=0;}
static void fail(const W*s){MessageBoxW(0,s,WSTR("SnowDesktop - blad"),0x10);ExitProcess(1);}
static int exists(const W*s){D a=GetFileAttributesW(s);return a!=0xffffffffUL && !(a&16);}
void entry(void){
 D n=GetModuleFileNameW(0,folder,32768);if(!n||n>=10000)fail(WSTR("Nie mozna odczytac sciezki programu lub jest zbyt dluga."));
 while(n&&folder[n-1]!=L'\\')n--;if(!n)fail(WSTR("Nie mozna odczytac folderu."));folder[n]=0;
 copy(source,folder);append(source,WSTR("SnowDesktop.cs"));copy(out,folder);append(out,WSTR("SnowDesktop.exe"));copy(logfile,folder);append(logfile,WSTR("Kompilacja.log"));
 if(!exists(source))fail(WSTR("Brak SnowDesktop.cs. Rozpakuj caly plik ZIP do zwyklego folderu."));
 n=GetWindowsDirectoryW(win,32768);if(!n||n>=32768)fail(WSTR("Nie mozna znalezc folderu Windows."));
 copy(compiler,win);append(compiler,WSTR("\\Microsoft.NET\\Framework64\\v4.0.30319\\csc.exe"));
 if(!exists(compiler)){copy(compiler,win);append(compiler,WSTR("\\Microsoft.NET\\Framework\\v4.0.30319\\csc.exe"));}
 if(!exists(compiler))fail(WSTR("Brak kompilatora .NET Framework 4.x w Windows. Wlacz lub napraw .NET Framework 4.8."));
 quote(cmd,compiler);append(cmd,WSTR(" /nologo /target:winexe /platform:anycpu /optimize+ /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:"));quote(cmd,out);append(cmd,WSTR(" "));quote(cmd,source);
 SI si;PI pi;SA sa;zero(&si,sizeof(si));zero(&pi,sizeof(pi));zero(&sa,sizeof(sa));sa.nLength=sizeof(sa);sa.bInheritHandle=1;si.cb=sizeof(si);
 H log=CreateFileW(logfile,0x40000000UL,1,&sa,2,0x80,0);H nul=CreateFileW(WSTR("NUL"),0x80000000UL,3,&sa,3,0x80,0);
 if(log!=(H)-1 && nul!=(H)-1){si.dwFlags=0x100;si.hStdInput=nul;si.hStdOutput=log;si.hStdError=log;}
 B ok=CreateProcessW(compiler,cmd,0,0,si.dwFlags!=0,0x08000000UL,0,folder,&si,&pi);
 if(log!=(H)-1)CloseHandle(log);if(nul!=(H)-1)CloseHandle(nul);
 if(!ok)fail(WSTR("Nie mozna uruchomic kompilatora .NET Framework."));
 WaitForSingleObject(pi.hProcess,0xffffffffUL);D code=1;GetExitCodeProcess(pi.hProcess,&code);CloseHandle(pi.hThread);CloseHandle(pi.hProcess);
 if(code||!exists(out))fail(WSTR("Kompilacja nie powiodla sie. Sprawdz plik Kompilacja.log. Jesli SnowDesktop juz dziala, zamknij go i sprobuj ponownie."));
 zero(&si,sizeof(si));zero(&pi,sizeof(pi));si.cb=sizeof(si);cmd[0]=0;quote(cmd,out);
 if(!CreateProcessW(out,cmd,0,0,0,0,0,folder,&si,&pi))fail(WSTR("SnowDesktop.exe powstal, ale nie mozna go uruchomic."));
 CloseHandle(pi.hThread);CloseHandle(pi.hProcess);ExitProcess(0);
}
