using System;
using System.Drawing;
using System.Windows.Forms;
public sealed class OptionsForm:Form {
 public OptionsForm(){BuildOptionsMenu();}
 SchemaCardsPanel Cards {get{return (SchemaCardsPanel)Controls[0];}}
 ContextMenuStrip captionOptions;
 void BuildOptionsMenu(){Text="Label of Legends · Prototype • Options ▾";captionOptions=new ContextMenuStrip{Cursor=HandPointers.Point,BackColor=WebStyle.PanelColor,ForeColor=WebStyle.Ink,Renderer=new DarkOptionsRenderer(),Name="globalOptions",ShowImageMargin=false};PopulateOptions(captionOptions.Items);FormClosed+=delegate{captionOptions.Dispose();};}
 Rectangle CaptionOptionsBounds(){int border=WindowState==FormWindowState.Maximized?0:SystemInformation.FrameBorderSize.Width;int prefix=TextRenderer.MeasureText("Label of Legends · Prototype • ",SystemFonts.CaptionFont,Size.Empty,TextFormatFlags.NoPadding).Width;int width=TextRenderer.MeasureText("Options ▾",SystemFonts.CaptionFont,Size.Empty,TextFormatFlags.NoPadding).Width+12;int left=Left+border+SystemInformation.SmallIconSize.Width+8+prefix;return new Rectangle(left,Top+border,width,SystemInformation.CaptionHeight);}
 void ShowCaptionOptions(){if(!Cards.Enabled||captionOptions==null||!Enabled||WindowState==FormWindowState.Minimized)return;PopulateOptions(captionOptions.Items);var bounds=CaptionOptionsBounds();Activate();captionOptions.Show(this,PointToClient(new Point(bounds.Left,bounds.Bottom)),ToolStripDropDownDirection.BelowRight);}
 static Point CaptionPoint(IntPtr value){long packed=value.ToInt64();return new Point(unchecked((short)(packed&65535)),unchecked((short)((packed>>16)&65535)));}
 protected override void WndProc(ref Message m){if(captionOptions!=null){if((m.Msg==0xA1||m.Msg==0xA3)&&CaptionOptionsBounds().Contains(CaptionPoint(m.LParam))){ShowCaptionOptions();m.Result=IntPtr.Zero;return;}if(m.Msg==0xA0&&CaptionOptionsBounds().Contains(CaptionPoint(m.LParam)))Cursor.Current=Cursors.Hand;}base.WndProc(ref m);}
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(keyData==(Keys.Alt|Keys.O)){ShowCaptionOptions();return true;}return base.ProcessCmdKey(ref msg,keyData);}

 void PopulateOptions(ToolStripItemCollection items){
  while(items.Count>0)items[0].Dispose();
  var zoom=new ToolStripMenuItem(Ui.T("Zoom des schémas","Diagram zoom")){Name="schemaZoomMenu"};
  foreach(int value in Ui.Choices){
   int percent=value;
   var item=new ToolStripMenuItem(value+" %"){Name="zoom"+value,Checked=Ui.Zoom==value};
   item.Click+=delegate{Ui.SetZoom(percent);};
   zoom.DropDownItems.Add(item);
  }
  var language=new ToolStripMenuItem(Ui.T("Langue","Language")){Name="languageMenu"};
  foreach(bool en in new[]{false,true}){
   bool english=en;
   var item=new ToolStripMenuItem(en?"English":"Français"){Name=en?"en":"fr",Checked=en==Ui.English};
   item.Click+=delegate{if(english!=Ui.English&&Ui.Toggle())Cards.RefreshLanguage();};
   language.DropDownItems.Add(item);
  }
  items.Add(zoom);items.Add(language);
 }

}
