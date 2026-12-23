using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Linq;
public class Mark {
 public string Text; public string[] Aliases;public double? Numeric;public int[][] Extras;
 public int[] Box;
}
public class Sheet {
 public string Title,Path,Folder,Caption,Credit,Note,SourceExtension;public int[] Crop;public int[][] Blanks,Groups;public List<Sheet> Others=new List<Sheet>();public IEnumerable<Sheet> Pages(){return new[]{this}.Concat(Others);}
 public int Width,Height;
 public List<Mark> Marks=new List<Mark>();
}
static class Pdf {
 const string dll="pdfium.dll";
 [DllImport(dll)] static extern void FPDF_InitLibrary();
 [DllImport(dll)] static extern IntPtr FPDF_LoadMemDocument(IntPtr bytes,int len,IntPtr pwd);
 [DllImport(dll)] static extern void FPDF_CloseDocument(IntPtr d);
 [DllImport(dll)] static extern int FPDF_GetPageCount(IntPtr d);
 [DllImport(dll)] static extern IntPtr FPDF_LoadPage(IntPtr d,int i);
 [DllImport(dll)] static extern void FPDF_ClosePage(IntPtr p);
 [DllImport(dll)] static extern double FPDF_GetPageWidth(IntPtr p);
 [DllImport(dll)] static extern double FPDF_GetPageHeight(IntPtr p);
 [DllImport(dll)] static extern IntPtr FPDFBitmap_CreateEx(int w,int h,int fmt,IntPtr data,int stride);
 [DllImport(dll)] static extern void FPDFBitmap_Destroy(IntPtr b);
 [DllImport(dll)] static extern void FPDFBitmap_FillRect(IntPtr b,int x,int y,int w,int h,uint color);
 [DllImport(dll)] static extern void FPDF_RenderPageBitmap(IntPtr b,IntPtr p,int x,int y,int w,int h,int r,int flags);
 [DllImport(dll)] static extern IntPtr FPDFText_LoadPage(IntPtr p);
 [DllImport(dll)] static extern void FPDFText_ClosePage(IntPtr p);
 [DllImport(dll)] static extern int FPDFText_CountChars(IntPtr p);
 [DllImport(dll)] static extern uint FPDFText_GetUnicode(IntPtr t,int i);
 [DllImport(dll)] static extern int FPDFText_GetCharBox(IntPtr t,int i,out double l,out double r,out double b,out double top);
 [DllImport(dll)] static extern int FPDF_PageToDevice(IntPtr p,int x,int y,int w,int h,int r,double px,double py,out int dx,out int dy);
 static Pdf(){FPDF_InitLibrary();}
 public static Sheet Import(string path,string folder,string storage){
  byte[] bytes=File.ReadAllBytes(path);
  var pin=GCHandle.Alloc(bytes,GCHandleType.Pinned);
  IntPtr doc=IntPtr.Zero,page=IntPtr.Zero,text=IntPtr.Zero;
  try{
   doc=FPDF_LoadMemDocument(pin.AddrOfPinnedObject(),bytes.Length,IntPtr.Zero);
   if(doc==IntPtr.Zero||FPDF_GetPageCount(doc)!=1)throw new Exception(Ui.T("Un PDF non protégé d’une seule page est requis.","Choose an unprotected single-page PDF."));
   page=FPDF_LoadPage(doc,0);
   if(page==IntPtr.Zero)throw new Exception(Ui.T("Page illisible","Unreadable page"));
   double pw=FPDF_GetPageWidth(page),ph=FPDF_GetPageHeight(page);
   double scale=2000/Math.Max(pw,ph);
   var s=new Sheet{Title=Path.GetFileNameWithoutExtension(path),Path=Path.Combine(storage,Guid.NewGuid().ToString("N")+".png"),Folder=folder,Width=(int)Math.Round(pw*scale),Height=(int)Math.Round(ph*scale)};
   int w=s.Width,h=s.Height;
   text=FPDFText_LoadPage(page);
   if(text!=IntPtr.Zero){
    var line=new StringBuilder();Rectangle rect=Rectangle.Empty,prev=Rectangle.Empty;
    Action flush=delegate{
     if(line.Length>0&&!rect.IsEmpty)s.Marks.Add(new Mark{Text=line.ToString().Trim(),Box=new[]{Math.Max(0,rect.Left-3),Math.Max(0,rect.Top-3),Math.Min(w,rect.Right+3),Math.Min(h,rect.Bottom+3)}});
     line.Clear();rect=prev=Rectangle.Empty;
    };
    int count=FPDFText_CountChars(text);
    for(int i=0;i<count;i++){
     int u=(int)FPDFText_GetUnicode(text,i);
     if(u==10||u==13){flush();continue;}
     if(u<32||u>0x10ffff||(u>=55296&&u<=57343))continue;
     if(u==32||u==160){if(line.Length>0)line.Append(' ');continue;}
     double left,right,bottom,top;int x,y,X,Y;
     if(FPDFText_GetCharBox(text,i,out left,out right,out bottom,out top)==0)continue;
     FPDF_PageToDevice(page,0,0,w,h,0,left,top,out x,out y);
     FPDF_PageToDevice(page,0,0,w,h,0,right,bottom,out X,out Y);
     var box=Rectangle.Intersect(new Rectangle(0,0,w,h),Rectangle.FromLTRB(Math.Min(x,X),Math.Min(y,Y),Math.Max(x,X),Math.Max(y,Y)));
     if(box.Width<1||box.Height<1)continue;
     if(!prev.IsEmpty&&(box.Left-prev.Right>Math.Max(10,rect.Height)||box.Right<prev.Left||box.Top>rect.Bottom||box.Bottom<rect.Top))flush();
     line.Append(char.ConvertFromUtf32(u));rect=rect.IsEmpty?box:Rectangle.Union(rect,box);prev=box;
    }
    flush();
   }
   using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
    var buf=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,bmp.PixelFormat);
    var b=FPDFBitmap_CreateEx(w,h,4,buf.Scan0,buf.Stride);
    try{
     if(b==IntPtr.Zero)throw new Exception(Ui.T("Image illisible","Unreadable image"));
     FPDFBitmap_FillRect(b,0,0,w,h,0xffffffff);
     FPDF_RenderPageBitmap(b,page,0,0,w,h,0,1);
    }finally{if(b!=IntPtr.Zero)FPDFBitmap_Destroy(b);bmp.UnlockBits(buf);}
    bmp.Save(s.Path,ImageFormat.Png);
   }
   return s;
  }finally{
   if(text!=IntPtr.Zero)FPDFText_ClosePage(text);
   if(page!=IntPtr.Zero)FPDF_ClosePage(page);
   if(doc!=IntPtr.Zero)FPDF_CloseDocument(doc);pin.Free();
  }
 }
}

