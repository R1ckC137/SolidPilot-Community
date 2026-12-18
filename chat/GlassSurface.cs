using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// A single retained premultiplied texture. It belongs to our click-through
// window, never to the SOLIDWORKS OpenGL context. Rendering doesn't require a
// screen copy, activation notifications, a Present loop, or CAD redraws.
internal sealed class GlassSurface : IDisposable
{
    [DllImport("d3d11.dll", ExactSpelling=true)]
    static extern int D3D11CreateDevice(IntPtr adapter, int driver, IntPtr software,
        uint flags, IntPtr levels, uint count, uint sdk, out IntPtr device, out int level, out IntPtr context);
    [DllImport("dcomp.dll",ExactSpelling=true)]
    static extern int DCompositionCreateDevice(IntPtr dxgi, ref Guid iid, out IntPtr device);

    [StructLayout(LayoutKind.Sequential)]
    struct Box { public int left,top,front,right,bottom,back; }
    delegate int TargetFn(IntPtr self, IntPtr window, int topmost, out IntPtr target);
    delegate int CreateFn(IntPtr self,out IntPtr obj);
    delegate int SurfaceFn(IntPtr self,int w,int h,int fmt,int alpha,out IntPtr obj);
    delegate int SetFn(IntPtr self, IntPtr value);
    delegate int MethodFn(IntPtr self);
    delegate int BeginFn(IntPtr self,IntPtr rect,ref Guid iid,out IntPtr update,out Point offset);
    delegate void UploadFn(IntPtr context,IntPtr target,uint index,ref Box box,IntPtr source,int pitch,int depthPitch);
    // Only the documented, immutable base interfaces from dcomp.h and d3d11.h.
    static T Method<T>(IntPtr self,int slot) where T:class {
        if(self==IntPtr.Zero)throw new ObjectDisposedException("GlassSurface");
        var entry=Marshal.ReadIntPtr(Marshal.ReadIntPtr(self),slot*IntPtr.Size);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(entry,typeof(T));
    }
    static void Check(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr);}
    static void Drop(ref IntPtr ptr){
        if(ptr==IntPtr.Zero)return;
        var value=ptr;ptr=IntPtr.Zero;Marshal.Release(value);
    }
    IntPtr context,device,target,visual,surface;
    Size size;
    public GlassSurface(IntPtr hwnd) {
        var gpu=IntPtr.Zero;var dx=IntPtr.Zero;
        try {
            int level;
            // D3D11_CREATE_DEVICE_BGRA_SUPPORT. WARP is available without a GPU.
            int hr=D3D11CreateDevice(IntPtr.Zero,1,IntPtr.Zero,32,IntPtr.Zero,0,7,out gpu,out level,out context);
            if(hr<0)Check(D3D11CreateDevice(IntPtr.Zero,5,IntPtr.Zero,32,IntPtr.Zero,0,7,out gpu,out level,out context));
            var idxgi=new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
            Check(Marshal.QueryInterface(gpu,ref idxgi,out dx));
            var iid=new Guid("c37ea93a-e7aa-450d-b16f-9746cb0407f3");
            Check(DCompositionCreateDevice(dx,ref iid,out device));
            Check(Method<TargetFn>(device,6)(device,hwnd,1,out target));
            Check(Method<CreateFn>(device,7)(device,out visual));
            Check(Method<SetFn>(target,3)(target,visual)); // IDCompositionTarget.SetRoot
        } catch {Dispose();throw;}
        finally {Drop(ref dx);Drop(ref gpu);}
    }
    public void SetFrame(Bitmap frame) {
        bool resize=frame.Size!=size || surface==IntPtr.Zero;
        if(resize) {
            Drop(ref surface);
            // B8G8R8A8_UNORM + PREMULTIPLIED
            Check(Method<SurfaceFn>(device,8)(device,frame.Width,frame.Height,87,1,out surface));
            size=frame.Size;
        }
        var id=new Guid("cafcb56c-6ac3-4889-bf47-9e23bbd260ec"); // IDXGISurface
        IntPtr update,texture=IntPtr.Zero;Point offset;
        Check(Method<BeginFn>(surface,3)(surface,IntPtr.Zero,ref id,out update,out offset));
        try {
            var iid=new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"); // ID3D11Texture2D
            Check(Marshal.QueryInterface(update,ref iid,out texture));
            var box=new Box{left=offset.X,top=offset.Y,right=offset.X+size.Width,bottom=offset.Y+size.Height,back=1};
            var data=frame.LockBits(new Rectangle(Point.Empty,size),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try{
                if(data.Stride<4*size.Width)throw new InvalidOperationException("Unexpected row stride");
                // ID3D11DeviceContext.UpdateSubresource
                Method<UploadFn>(context,48)(context,texture,0,ref box,data.Scan0,data.Stride,0);
            } finally{frame.UnlockBits(data);}
        } finally{
            Drop(ref texture);Drop(ref update);
            Check(Method<MethodFn>(surface,4)(surface)); // EndDraw
        }
        if(resize)Check(Method<SetFn>(visual,15)(visual,surface)); // SetContent
        Check(Method<MethodFn>(device,3)(device)); // Commit
    }
    public void Dispose(){
        Drop(ref surface);Drop(ref visual);Drop(ref target);Drop(ref device);Drop(ref context);
    }
}


