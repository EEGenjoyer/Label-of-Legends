﻿using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml.Linq;

public sealed class WebButton:Button {
 bool hovering;
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hovering=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hovering=false;Invalidate();}
 protected override void OnVisibleChanged(EventArgs e){if(!Visible)hovering=false;base.OnVisibleChanged(e);}
 public WebButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint,true);}
 protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Parent==null?SystemColors.Control:Parent.BackColor);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;Color face=hovering&&Enabled&&BackColor==WebStyle.Cyan?WebStyle.Purple:BackColor;bool light=BackColor==WebStyle.PanelColor;var rect=light?new RectangleF(1.0f,1.0f,Math.Max(1,Width-5),Math.Max(1,Height-6)):new RectangleF(.5f,.5f,Width-1,Height-1);if(light&&Enabled){for(int layer=2;layer>=1;layer--){using(var path=WebStyle.Round(new RectangleF(1.5f,1.5f+layer,Math.Max(1,Width-5),Math.Max(1,Height-6)),9))using(var brush=new SolidBrush(Color.FromArgb(12,33,67,76)))e.Graphics.FillPath(brush,path);}}using(var path=WebStyle.Round(rect,9)){using(var brush=new SolidBrush(Enabled?face:WebStyle.Raised))e.Graphics.FillPath(brush,path);using(var pen=new Pen(light?WebStyle.Edge:face,light?1.3f:1f))e.Graphics.DrawPath(pen,path);}var textBounds=Rectangle.Round(rect);TextRenderer.DrawText(e.Graphics,Text,Font,textBounds,Enabled?ForeColor:WebStyle.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(Name=="removeSheet"?TextFormatFlags.WordBreak:TextFormatFlags.Default));if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(textBounds,-5,-5));}
}
public static class WebStyle {
 public static readonly Color Canvas=Color.FromArgb(16,22,34),PanelColor=Color.FromArgb(25,34,51),Raised=Color.FromArgb(37,50,70),
  Ink=Color.FromArgb(237,241,250),Muted=Color.FromArgb(189,202,218),Edge=Color.FromArgb(66,84,110),
  Cyan=Color.FromArgb(101,232,250),Purple=Color.FromArgb(196,172,255);
 public static void RoundedTray(Control tray){
  tray.Resize+=delegate{
   if(tray.Width<2||tray.Height<2)return;
   using(var path=Round(new RectangleF(0,0,tray.Width,tray.Height),20)){
    var previous=tray.Region;tray.Region=new Region(path);if(previous!=null)previous.Dispose();
   }
   tray.Invalidate();
  };
  tray.Paint+=delegate(object sender,PaintEventArgs e){
   e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var outline=Round(new RectangleF(1,1,tray.Width-2,tray.Height-2),19))
   using(var pen=new Pen(Purple,1.5f)){
    using(var outside=new Region(tray.ClientRectangle)){
     outside.Exclude(outline);
     using(var background=new SolidBrush(Canvas))e.Graphics.FillRegion(background,outside);
    }
    e.Graphics.DrawPath(pen,outline);
   }
  };
 }
 public static System.Drawing.Drawing2D.GraphicsPath Round(RectangleF r,float radius){var p=new System.Drawing.Drawing2D.GraphicsPath();float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 static void Surface(Control c,int radius){if(c.AccessibleDescription=="rounded-surface")return;c.AccessibleDescription="rounded-surface";c.Resize+=delegate{c.Invalidate();};c.Paint+=delegate(object sender,PaintEventArgs e){if(c.Width<10||c.Height<10)return;e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;bool card=c.Name.StartsWith("modeCard")||c.Name=="settingsCard";Color background=c.Parent==null?WebStyle.Canvas:c.Parent.BackColor;if(card){using(var bg=new SolidBrush(background))e.Graphics.FillRectangle(bg,c.ClientRectangle);for(int layer=3;layer>=1;layer--){using(var shadow=Round(new RectangleF(2.5f,2.5f+layer,c.Width-7,c.Height-8),radius)){using(var brush=new SolidBrush(Color.FromArgb(7+layer*2,33,67,76)))e.Graphics.FillPath(brush,shadow);}}using(var path=Round(new RectangleF(1.5f,1.5f,c.Width-7,c.Height-8),radius)){using(var fill=new SolidBrush(WebStyle.PanelColor))e.Graphics.FillPath(fill,path);using(var pen=new Pen(WebStyle.Edge,1.4f))e.Graphics.DrawPath(pen,path);}}else{using(var path=Round(new RectangleF(.5f,.5f,c.Width-1,c.Height-1),radius)){using(var outside=new Region(c.ClientRectangle)){outside.Exclude(path);using(var bg=new SolidBrush(background))e.Graphics.FillRegion(bg,outside);}using(var pen=new Pen(WebStyle.Edge))e.Graphics.DrawPath(pen,path);}}};}
 public static void Apply(Control root){foreach(Control c in root.Controls){if(c is TextBoxBase)c.Cursor=Cursors.IBeam;else if(c is ComboBox)c.Cursor=HandPointers.Point;if(c is TextBoxBase || c is ListBox || c is ListView){c.BackColor=Raised;c.ForeColor=Ink;}var button=c as Button;if(button!=null){if(button.Cursor!=HandPointers.Open)button.Cursor=HandPointers.Point;button.Font=new Font("Segoe UI",10);button.FlatAppearance.BorderSize=0;}var combo=c as ComboBox;if(combo!=null){combo.FlatStyle=FlatStyle.Flat;combo.BackColor=Raised;combo.ForeColor=Ink;
   if(combo.DrawMode==DrawMode.Normal){
    combo.DrawMode=DrawMode.OwnerDrawFixed;combo.ItemHeight=combo.Font.Height+6;
    combo.DrawItem+=delegate(object sender,DrawItemEventArgs e){
     var field=(ComboBox)sender;
     bool active=(e.State & DrawItemState.Selected)!=0;
     using(var brush=new SolidBrush(active?Purple:Raised))e.Graphics.FillRectangle(brush,e.Bounds);
     string text=e.Index>=0?field.GetItemText(field.Items[e.Index]):field.Text;
     TextRenderer.DrawText(e.Graphics,text,field.Font,e.Bounds,active?Canvas:Ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    };
   }}if(c.Name.StartsWith("modeCard")||c.Name=="settingsCard"){c.BackColor=WebStyle.PanelColor;Surface(c,18);}if(c.Name=="bankStatus"){Surface(c,10);c.BackColor=WebStyle.Raised;}Apply(c);}}
}
public sealed partial class SchemaCardsPanel:UserControl {
 readonly CardList cards=new CardList();readonly Label title=new Label(),subtitle=new Label();readonly TextBox filter=new TextBox();readonly Button previous=new WebButton();
 public SchemaCardsPanel(){Dock=DockStyle.Fill;BackColor=WebStyle.Canvas;Padding=new Padding(28);var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));foreach(int h in new[]{50,36,48,42})layout.RowStyles.Add(new RowStyle(SizeType.Absolute,h));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));Controls.Add(layout);title.Dock=DockStyle.Fill;title.Font=new Font("Segoe UI",24,FontStyle.Bold);subtitle.Dock=DockStyle.Fill;layout.Controls.Add(title,0,0);layout.Controls.Add(subtitle,0,1);
 var tools=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=true};previous.Name="backToSubjects";previous.AutoSize=true;previous.Padding=new Padding(12,6,12,6);previous.BackColor=WebStyle.PanelColor;previous.Click+=delegate{current=Store.Parent(current);filter.Clear();Render();};tools.Controls.Add(previous);foreach(var pair in new[]{Tuple.Create(Ui.T("Importer des fichiers…","Import files…"),(Action)Pick),Tuple.Create(Ui.T("Importer un dossier…","Import folder…"),(Action)Folder),Tuple.Create(Ui.T("Organisation des dossiers","Organize library"),(Action)Organize)}){var entry=pair;var button=new WebButton{Text=entry.Item1,AutoSize=true,Padding=new Padding(12,6,12,6),BackColor=WebStyle.PanelColor};button.Click+=delegate{entry.Item2();Render();};tools.Controls.Add(button);}RefreshLanguage=delegate{
  int i=0;
  var names=new[]{Ui.T("Importer des fichiers…","Import files…"),Ui.T("Importer un dossier…","Import folder…"),Ui.T("Organisation des dossiers","Organize library")};
  foreach(Control b in tools.Controls)if(b!=previous)b.Text=names[i++];
  filter.AccessibleName=Ui.T("Rechercher une discipline ou un entraînement","Search subjects or exercises");
  trayCaption.Text=Ui.T("Combiner des schémas\nGlissez les fiches ici","Combine diagrams\nDrop cards here");
  Render();RefreshTray();
 };
 layout.Controls.Add(tools,0,2);filter.Dock=DockStyle.Fill;filter.Margin=new Padding(0,6,0,10);filter.AccessibleName=Ui.T("Rechercher une discipline ou un entraînement","Search subjects or exercises");filter.TextChanged+=delegate{Render();};layout.Controls.Add(filter,0,3);cards.Name="schemaCards";cards.Dock=DockStyle.Fill;cards.AutoScroll=true;cards.WrapContents=true;cards.Padding=new Padding(0,8,0,0);var workspace=new Panel{Dock=DockStyle.Fill};
 var viewport=new Panel{Dock=DockStyle.Fill,Padding=new Padding(0,0,14,0)};
 viewport.Controls.Add(cards);
 var rail=new CardScrollRail(cards);
 viewport.Controls.Add(rail);rail.BringToFront();
 workspace.Controls.Add(viewport);workspace.Controls.Add(BuildTray());layout.Controls.Add(workspace,0,4);cards.Resize+=delegate{LayoutCards();};EnableImport();Render();}

 public Action RefreshLanguage; Label trayCaption; readonly List<Sheet> selection=new List<Sheet>();
 readonly FlowLayoutPanel trayItems=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true};
 readonly Button launchAll=new WebButton{Dock=DockStyle.Bottom,Height=50,FlatStyle=FlatStyle.Flat,BackColor=WebStyle.Cyan,ForeColor=WebStyle.Canvas};
 Control BuildTray(){
  var tray=new Panel{Name="selectionTray",Dock=DockStyle.Right,Width=254,Padding=new Padding(14),BackColor=WebStyle.PanelColor,ForeColor=WebStyle.Ink};WebStyle.RoundedTray(tray);
  var caption=trayCaption=new Label{Dock=DockStyle.Top,Height=72,Text=Ui.T("Combiner des schémas\nGlissez les fiches ici","Combine diagrams\nDrop cards here"),ForeColor=WebStyle.Purple,Font=new Font("Segoe UI",11,FontStyle.Bold)};
  tray.Controls.Add(trayItems);tray.Controls.Add(caption);tray.Controls.Add(launchAll);
  trayItems.Paint+=delegate(object sender,PaintEventArgs e){
   if(insertion<0||selection.Count==0)return;
   int y=insertion==selection.Count?trayItems.Controls[insertion-1].Bottom+2:trayItems.Controls[insertion].Top-2;
   using(var pen=new Pen(WebStyle.Cyan,3))e.Graphics.DrawLine(pen,3,y,trayItems.ClientSize.Width-3,y);
  };
  launchAll.Click+=OpenCombined;EnableDrop(tray);RefreshTray();return tray;
 }
 int insertion=-1;
 void ShowInsertion(int index){
  if(insertion==index)return;
  insertion=index;trayItems.Invalidate();
 }
 int DropIndex(int screenY){
  int y=trayItems.PointToClient(new Point(0,screenY)).Y;
  int i=0;
  foreach(Control row in trayItems.Controls){if(y<row.Top+row.Height/2)break;i++;}
  return i;
 }
 void PreviewDrop(object sender,DragEventArgs e){
  if(!e.Data.GetDataPresent(typeof(Sheet)))return;
  bool move=(e.AllowedEffect & DragDropEffects.Move)!=0;
  e.Effect=move?DragDropEffects.Move:DragDropEffects.Copy;
  if(move){
   int y=trayItems.PointToClient(new Point(e.X,e.Y)).Y;
   if(trayItems.VerticalScroll.Visible && (y<20||y>trayItems.Height-20))
    trayItems.AutoScrollPosition=new Point(0,Math.Max(0,-trayItems.AutoScrollPosition.Y+(y<20?-14:14)));
   ShowInsertion(DropIndex(e.Y));
  }
 }
 void EnableDrop(Control control){
  control.AllowDrop=true;
  control.DragEnter+=PreviewDrop;control.DragOver+=PreviewDrop;
  control.DragLeave+=delegate{ShowInsertion(-1);};
  control.DragDrop+=delegate(object sender,DragEventArgs e){
   ShowInsertion(-1);
   var sheet=e.Data.GetData(typeof(Sheet)) as Sheet;
   if(sheet==null)return;
   int from=selection.IndexOf(sheet);
   if(from<0 || (e.AllowedEffect & DragDropEffects.Move)==0){SelectSheet(sheet);return;}
   int target=DropIndex(e.Y);
   if(target>from)target--;
   if(from==target)return;
   selection.RemoveAt(from);selection.Insert(target,sheet);RefreshTray();
   trayItems.ScrollControlIntoView(trayItems.Controls[target]);
  };
  foreach(Control child in control.Controls)EnableDrop(child);
 }
 void SelectSheet(Sheet sheet){
  if(selection.Any(x=>String.Equals(x.Path,sheet.Path,StringComparison.OrdinalIgnoreCase)))return;
  selection.Add(sheet);RefreshTray();
 }
 void RefreshTray(){
  foreach(Control old in trayItems.Controls.Cast<Control>().ToArray())old.Dispose();
  foreach(var sheet in selection){
   var item=sheet;
   var row=new Panel{Width=202,Height=62,Margin=new Padding(3,5,3,5),BackColor=WebStyle.PanelColor};
   var handle=new WebButton{Name="removeSheet",Dock=DockStyle.Fill,Text="≡  "+Display(item.Title),BackColor=WebStyle.Raised,ForeColor=WebStyle.Ink,Cursor=HandPointers.Open};
   Point origin=Point.Empty;
   handle.MouseDown+=delegate(object sender,MouseEventArgs e){origin=e.Location;};
   handle.MouseMove+=delegate(object sender,MouseEventArgs e){
    if(e.Button!=MouseButtons.Left || (Math.Abs(e.X-origin.X)<5 && Math.Abs(e.Y-origin.Y)<5))return;
    try{HandPointers.Drag(handle,item,DragDropEffects.Move);}finally{ShowInsertion(-1);}
   };
   var remove=new WebButton{Name="removeSelected",Cursor=HandPointers.Point,Dock=DockStyle.Right,Width=30,Text="×",BackColor=WebStyle.Raised,ForeColor=WebStyle.Purple};
   row.Controls.Add(handle);row.Controls.Add(remove);
   remove.AccessibleName=Ui.T("Retirer ","Remove ")+item.Title;
   remove.Click+=delegate{selection.Remove(item);RefreshTray();};EnableDrop(row);trayItems.Controls.Add(row);
  }
  launchAll.Text=Display(Ui.T("Lancer la sélection","Start selection"))+" ("+selection.Count+")";launchAll.Enabled=selection.Count>=2;
 }
 void MakeDraggable(TableLayoutPanel card,Sheet sheet){
  var add=new WebButton{BackColor=WebStyle.Raised,Text=Ui.T("+ Ajouter à la sélection","+ Add to selection"),Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,ForeColor=WebStyle.Purple};
  var old=card.GetControlFromPosition(0,1);old.Dispose();card.Controls.Add(add,0,1);
  add.Click+=delegate{SelectSheet(sheet);};
  foreach(Control c in new Control[]{card,card.GetControlFromPosition(0,0),add}){
   c.Cursor=HandPointers.Open;Point start=Point.Empty;
   c.MouseDown+=delegate(object sender,MouseEventArgs e){start=e.Location;};
   c.MouseMove+=delegate(object sender,MouseEventArgs e){
    if(e.Button==MouseButtons.Left && (Math.Abs(e.X-start.X)>5||Math.Abs(e.Y-start.Y)>5))HandPointers.Drag(c,sheet,DragDropEffects.Copy);
   };
  }
 }
 bool arrangingCards=false;
 void LayoutCards(){if(arrangingCards)return;arrangingCards=true;cards.SuspendLayout();try{int width=CardWidth(),headingHeight=76;var items=cards.Controls.OfType<TableLayoutPanel>().ToArray();foreach(var item in items){item.Width=width;var heading=item.GetControlFromPosition(0,0) as Label;if(heading==null)continue;heading.AutoEllipsis=false;int textWidth=Math.Max(1,width-item.Padding.Horizontal-heading.Margin.Horizontal);int measured=TextRenderer.MeasureText(heading.Text,heading.Font,new Size(textWidth,Int32.MaxValue),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height;headingHeight=Math.Max(headingHeight,measured+heading.Margin.Vertical+8);}foreach(var item in items){item.RowStyles[0].Height=headingHeight;item.Height=224+headingHeight-76;}}finally{cards.ResumeLayout();arrangingCards=false;}}
 int CardWidth(){int available=Math.Max(1,cards.ClientSize.Width-cards.Padding.Horizontal);int columns=Math.Max(1,Math.Min(3,available/256));return Math.Max(1,available/columns-16);}
 void AddCard(string name,string description,string action,EventHandler click,string controlName){var card=new TableLayoutPanel{Name="modeCard"+controlName,Width=CardWidth(),Height=224,ColumnCount=1,RowCount=3,Padding=new Padding(20),Margin=new Padding(0,0,16,16),BackColor=WebStyle.PanelColor};card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));card.RowStyles.Add(new RowStyle(SizeType.Absolute,76));card.RowStyles.Add(new RowStyle(SizeType.Percent,100));card.RowStyles.Add(new RowStyle(SizeType.Absolute,44));card.Controls.Add(new Label{Text=name,Dock=DockStyle.Fill,Font=new Font("Segoe UI",16,FontStyle.Bold)},0,0);card.Controls.Add(new Label{Text=description,Dock=DockStyle.Fill,ForeColor=WebStyle.Muted},0,1);var button=new WebButton{Name=controlName,Text=action,Dock=DockStyle.Fill,BackColor=WebStyle.Cyan,ForeColor=WebStyle.Canvas,Margin=Padding.Empty};button.Click+=click;card.Controls.Add(button,0,2);cards.Controls.Add(card);WebStyle.Apply(cards);}
}

sealed class DarkOptionsRenderer:ToolStripProfessionalRenderer {
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(WebStyle.PanelColor);}
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
  using(var brush=new SolidBrush(e.Item.Selected?WebStyle.Raised:WebStyle.PanelColor))e.Graphics.FillRectangle(brush,new Rectangle(Point.Empty,e.Item.Size));
 }
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.Selected?WebStyle.Cyan:WebStyle.Ink;base.OnRenderItemText(e);}
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){e.ArrowColor=WebStyle.Purple;base.OnRenderArrow(e);}
}


// Keep WinForms scrolling, focus tracking and wheel settings on the card list.
// Cover its system scrollbar with a wider pointer target and a narrow painted rail.
sealed class CardList:FlowLayoutPanel {
 public event Action PositionChanged;
 protected override void WndProc(ref Message m){
  const int NonClientPaint=0x85,Print=0x317,NonClient=2;
  if(m.Msg==NonClientPaint && VerticalScroll.Visible)return;
  if(m.Msg==Print && VerticalScroll.Visible)m.LParam=new IntPtr(m.LParam.ToInt32() & ~NonClient);
  base.WndProc(ref m);
 }
 protected override void OnMouseWheel(MouseEventArgs e){
  base.OnMouseWheel(e);
  if(PositionChanged!=null)PositionChanged();
 }
 public void Wheel(MouseEventArgs e){OnMouseWheel(e);}
}
sealed class CardScrollRail:Control {
 readonly CardList list;
 int offset;
 bool hover;
 public CardScrollRail(CardList source){
  list=source;Name="cardScrollRail";BackColor=WebStyle.Canvas;TabStop=false;
  SetStyle(ControlStyles.Selectable,false);
  SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);
  list.Resize+=delegate{Sync();};
  list.Layout+=delegate{Sync();};
  list.Scroll+=delegate{Invalidate();};
  list.PositionChanged+=Invalidate;
  ParentChanged+=delegate{Sync();};
 }
 int Range {get{return Math.Max(0,list.VerticalScroll.Maximum+1-list.ClientSize.Height);}}
 void Sync(){
  if(Parent==null)return;
  int width=Math.Max(22,SystemInformation.VerticalScrollBarWidth);
  SetBounds(list.Right-width,list.Top,width,list.Height);
  Visible=list.VerticalScroll.Visible;
  // Clip the native non-client strip, including when Windows prints the control offscreen.
  var previous=list.Region;
  list.Region=Visible?new Region(list.ClientRectangle):null;
  if(previous!=null)previous.Dispose();
  Invalidate();
 }
 int Track {get{return Math.Max(1,Height-16);}}
 int Thumb {get{return Math.Min(Track,Math.Max(36,(int)Math.Round(Track*Height/(double)(Height+Range))));}}
 int Travel {get{return Track-Thumb;}}
 int ThumbTop {get{return 8+(int)Math.Round(-list.AutoScrollPosition.Y*(double)Travel/Math.Max(1,Range));}}
 protected override void OnPaint(PaintEventArgs e){
  e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  int w=hover||Capture?9:7;
  using(var track=WebStyle.Round(new RectangleF((Width-7)/2f,8,7,Track),4))
  using(var thumb=WebStyle.Round(new RectangleF((Width-w)/2f,ThumbTop,w,Thumb),5))
  using(var bg=new SolidBrush(WebStyle.Raised))
  using(var accent=new SolidBrush(hover||Capture?WebStyle.Cyan:WebStyle.Purple)){
   e.Graphics.FillPath(bg,track);e.Graphics.FillPath(accent,thumb);
  }
 }
 void ScrollTo(int y){
  list.AutoScrollPosition=new Point(0,Math.Max(0,Math.Min(y,Range)));
  Invalidate();
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left)return;
  offset=e.Y-ThumbTop;
  if(offset<0||offset>=Thumb){
   Capture=false;ScrollTo(-list.AutoScrollPosition.Y+Math.Sign(offset)*Height);
  }else Capture=true;
  Invalidate();
 }
 protected override void OnMouseMove(MouseEventArgs e){
  if(Capture && e.Button==MouseButtons.Left && Travel>0)
   ScrollTo((int)Math.Round((e.Y-offset-8)*(double)Range/Travel));
 }
 protected override void OnMouseUp(MouseEventArgs e){Capture=false;Invalidate();}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();}
 protected override void OnMouseWheel(MouseEventArgs e){list.Wheel(e);}
}



static class HandPointers {
 public static readonly Cursor Point=Load("point",Cursors.Hand);
 public static readonly Cursor Open=Load("open",Cursors.Hand);
 public static readonly Cursor Closed=Load("closed",Cursors.SizeAll);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern IntPtr LoadImage(IntPtr instance,string path,uint type,int width,int height,uint flags);
 static Cursor Load(string name,Cursor fallback){
  var root=Path.GetDirectoryName(typeof(HandPointers).Assembly.Location);
  var file=Path.Combine(root,"_Training","assets",name+".cur");
  if(!File.Exists(file))return fallback;
  var handle=LoadImage(IntPtr.Zero,file,2,32,32,0x10); // IMAGE_CURSOR, LR_LOADFROMFILE
  return handle==IntPtr.Zero?fallback:new Cursor(handle);
 }
 static void Hold(object sender,GiveFeedbackEventArgs e){
  e.UseDefaultCursors=false;
  Cursor.Current=Closed;
 }
 public static void Drag(Control source,Sheet item,DragDropEffects effect){
  source.GiveFeedback+=Hold;
  try{Cursor.Current=Closed;source.DoDragDrop(item,effect);}
  finally{
   source.GiveFeedback-=Hold;
   // Re-evaluate the control under the pointer after a drop or Escape.
   var control=Control.FromChildHandle(WindowFromPoint(Cursor.Position));
   Cursor.Current=control==null?Cursors.Default:control.Cursor;
  }
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr WindowFromPoint(Point point);
}

