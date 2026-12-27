using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Keep the native ContextMenuStrip for tray activation, keyboard navigation and dismissal.
internal sealed class TrayMenu : ContextMenuStrip {
    readonly float scale;
    readonly Font hintFont;
    int Px(int dip) { return (int)Math.Round(dip*scale); }

    internal TrayMenu() {
        ShowItemToolTips=true;
        using(var g=Graphics.FromHwnd(IntPtr.Zero)) scale=g.DpiX/96f;
        if(SystemInformation.HighContrast)return;
        Renderer=new MenuPainter();
        BackColor=MenuPainter.Paper;
        hintFont=new Font(Font.FontFamily,Math.Max(8f,Font.SizeInPoints-0.5f),FontStyle.Regular);
        SizeChanged+=(s,e)=>RoundCorners();
        RoundCorners();
    }
    protected override void OnItemAdded(ToolStripItemEventArgs e) {
        if(hintFont!=null && e.Item is ToolStripMenuItem){
            if(Items.Count==1)e.Item.Font=hintFont;
            e.Item.Padding=new Padding(0,Px(5),Px(5),Px(5));
        }
        base.OnItemAdded(e);
    }
    void RoundCorners() {
        int radius=Px(10);
        if(Width<2*radius || Height<2*radius)return;
        using(var path=RoundRect(0,0,Width,Height,radius)) Region=new Region(path);
    }
    protected override void Dispose(bool disposing) {
        base.Dispose(disposing);
        if(disposing && hintFont!=null)hintFont.Dispose();
    }
    static GraphicsPath RoundRect(float x,float y,float w,float h,float radius){
        var path=new GraphicsPath();
        float d=Math.Min(2*radius,Math.Min(w,h));
        path.AddArc(x,y,d,d,180,90);
        path.AddArc(x+w-d,y,d,d,270,90);
        path.AddArc(x+w-d,y+h-d,d,d,0,90);
        path.AddArc(x,y+h-d,d,d,90,90);
        path.CloseFigure();
        return path;
    }
    sealed class MenuPainter : ToolStripRenderer {
        internal static readonly Color Paper=Color.FromArgb(252,251,255);
        static readonly Color Ink=Color.FromArgb(46,45,68), Sub=Color.FromArgb(98,98,124);
        static readonly Color Green=Color.FromArgb(0,98,82), Violet=Color.FromArgb(114,87,166);
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
            e.Graphics.Clear(Paper);
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
            var g=e.Graphics;
            var size=e.ToolStrip.ClientSize;
            if(size.Width<3 || size.Height<3)return;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=RoundRect(.5f,.5f,size.Width-1,size.Height-1,10*g.DpiX/96f))
            using(var pen=new Pen(Color.FromArgb(204,202,224)))g.DrawPath(pen,path);
        }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
            var g=e.Graphics;
            float s=g.DpiX/96f;
            if(!e.Item.Enabled || !e.Item.Selected || e.ToolStrip.ClientSize.Width<10*s)return;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=RoundRect(4*s,s,e.ToolStrip.ClientSize.Width-8*s,e.Item.Height-2*s,6*s))
            using(var brush=new SolidBrush(Color.FromArgb(236,233,251)))g.FillPath(brush,path);
        }
        static void Spark(Graphics g,Brush brush,float x,float y,float r){
            using(var star=new GraphicsPath()){
                float c=r*.22f;
                star.AddBezier(x,y-r,x+c,y-c,x+c,y-c,x+r,y);
                star.AddBezier(x+r,y,x+c,y+c,x+c,y+c,x,y+r);
                star.AddBezier(x,y+r,x-c,y+c,x-c,y+c,x-r,y);
                star.AddBezier(x-r,y,x-c,y-c,x-c,y-c,x,y-r);
                g.FillPath(brush,star);
            }
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
            float s=e.Graphics.DpiX/96f;
            if(!e.Item.Enabled){
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                float x=13*s,y=e.Item.Height/2f;
                using(var brush=new SolidBrush(Violet)){
                    Spark(e.Graphics,brush,x,y,5.5f*s);
                    Spark(e.Graphics,brush,x+5*s,y-5*s,2.6f*s);
                    Spark(e.Graphics,brush,x-5*s,y+4*s,2*s);
                }
            }
            int left=(int)Math.Round(26*s);
            var rect=new Rectangle(left,0,e.ToolStrip.ClientSize.Width-left,e.Item.Height);
            TextRenderer.DrawText(e.Graphics,e.Text,e.TextFont,rect,e.Item.Enabled?Ink:Sub,
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
            int inset=(int)Math.Round(10*e.Graphics.DpiX/96);
            int y=e.Item.Height/2;
            using(var pen=new Pen(Color.FromArgb(228,226,239)))
                e.Graphics.DrawLine(pen,inset,y,e.Item.Width-inset,y);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){
            var g=e.Graphics;
            float s=g.DpiX/96f, x=13*s, y=e.Item.Height/2f;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var pen=new Pen(Green,1.8f*s)){
                pen.StartCap=pen.EndCap=LineCap.Round;
                pen.LineJoin=LineJoin.Round;
                g.DrawLines(pen,new[]{new PointF(x-4*s,y),new PointF(x-s,y+3*s),new PointF(x+5*s,y-3*s)});
            }
        }
    }
}
