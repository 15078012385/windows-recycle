using System;
using System.Drawing;
using System.Runtime.InteropServices;
public static class IconGeometry {
    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int left,top,right,bottom; }
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32")] static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
    [DllImport("user32")] static extern bool ClientToScreen(IntPtr hwnd,ref Point pt);
    [DllImport("kernel32")] static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
    [DllImport("kernel32")] static extern IntPtr VirtualAllocEx(IntPtr proc,IntPtr address,UIntPtr size,uint type,uint protection);
    [DllImport("kernel32")] static extern bool VirtualFreeEx(IntPtr proc,IntPtr address,UIntPtr size,uint type);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32")] static extern bool WriteProcessMemory(IntPtr proc,IntPtr address,ref Rect value,UIntPtr size,out UIntPtr count);
    [DllImport("kernel32")] static extern bool ReadProcessMemory(IntPtr proc,IntPtr address,out Rect value,UIntPtr size,out UIntPtr count);
    public static Rectangle Read(IntPtr list,int index){
        // LVM_GETITEMRECT takes a RECT in the list view owner's address space.
        uint pid;GetWindowThreadProcessId(list,out pid);
        IntPtr proc=OpenProcess(0x38,false,pid);
        if(proc==IntPtr.Zero)return Rectangle.Empty;
        UIntPtr size=(UIntPtr)16;
        IntPtr ptr=VirtualAllocEx(proc,IntPtr.Zero,size,0x3000,4);
        try{
            Rect rect=new Rect();rect.left=1; // LVIR_ICON excludes the text label
            UIntPtr count;IntPtr ok;
            if(ptr==IntPtr.Zero || !WriteProcessMemory(proc,ptr,ref rect,size,out count) ||
                SendMessageTimeout(list,0x100e,(IntPtr)index,ptr,2,250,out ok)==IntPtr.Zero ||
                ok==IntPtr.Zero || !ReadProcessMemory(proc,ptr,out rect,size,out count))return Rectangle.Empty;
            Point origin=new Point(rect.left,rect.top);
            if(!ClientToScreen(list,ref origin))return Rectangle.Empty;
            return new Rectangle(origin,new Size(rect.right-rect.left,rect.bottom-rect.top));
        }finally{
            if(ptr!=IntPtr.Zero)VirtualFreeEx(proc,ptr,UIntPtr.Zero,0x8000);
            CloseHandle(proc);
        }
    }
}
