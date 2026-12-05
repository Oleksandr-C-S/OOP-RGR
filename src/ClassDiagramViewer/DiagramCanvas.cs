using System.Drawing.Drawing2D;
namespace ClassDiagramViewer;
public sealed class DiagramCanvas : Control
{
    private UmlModel model = new(Array.Empty<UmlClass>(),Array.Empty<UmlLink>());
    private readonly Dictionary<string,RectangleF> boxes = new();
    private float zoom=1; private PointF offset=new(20,20); private Point last; private bool dragging;
    private readonly Font heading=new("Segoe UI",11,FontStyle.Bold); private readonly Font body=new("Segoe UI",10);
    public DiagramCanvas() { DoubleBuffered=true; BackColor=Color.White; Dock=DockStyle.Fill; }
    public void SetModel(UmlModel value) { model=value; ResetView(); }
    public void ResetView() { zoom=1; offset=new(20,20); Invalidate(); }
    private SizeF LayoutDiagram(Graphics g)
    {
        boxes.Clear(); float y=20,maxX=20;
        for(int i=0;i<model.Classes.Count;i+=3)
        {
            float x=20,h=0;
            foreach(var c in model.Classes.Skip(i).Take(3))
            {
                float w=Math.Max(200,g.MeasureString(c.Id,heading).Width+24);
                foreach(var m in c.Members) w=Math.Max(w,g.MeasureString(m,body).Width+24);
                float height=54+Math.Max(1,c.Members.Count)*20;
                boxes[c.Id]=new(x,y,w,height); x+=w+75; h=Math.Max(h,height); maxX=Math.Max(maxX,x);
            }
            y+=h+85;
        }
        return new(maxX,y);
    }
    private void DrawDiagram(Graphics g)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias; LayoutDiagram(g);
        foreach(var link in model.Links)
        {
            if(!boxes.TryGetValue(link.From,out var a)||!boxes.TryGetValue(link.To,out var b)) continue;
            var ac=new PointF(a.X+a.Width/2,a.Y+a.Height/2); var bc=new PointF(b.X+b.Width/2,b.Y+b.Height/2);
            PointF Edge(RectangleF r, PointF center, PointF toward) { float dx=toward.X-center.X,dy=toward.Y-center.Y; float k=1/Math.Max(Math.Abs(dx)/(r.Width/2),Math.Abs(dy)/(r.Height/2)); return new(center.X+dx*k,center.Y+dy*k); }
            var start=Edge(a,ac,bc); var end=Edge(b,bc,ac);
            using var pen=new Pen(Color.SlateGray,1.6f); if(link.Kind=="realization") pen.DashStyle=DashStyle.Dash;
            g.DrawLine(pen,start,end);
            if(link.Kind!="association")
            {
                float dx=end.X-start.X,dy=end.Y-start.Y,len=MathF.Sqrt(dx*dx+dy*dy); if(len>0) { dx/=len;dy/=len; PointF[] triangle={end,new(end.X-dx*14-dy*7,end.Y-dy*14+dx*7),new(end.X-dx*14+dy*7,end.Y-dy*14-dx*7)}; g.FillPolygon(Brushes.White,triangle); g.DrawPolygon(Pens.SlateGray,triangle); }
            }
        }
        foreach(var c in model.Classes)
        {
            var r=boxes[c.Id]; g.FillRectangle(Brushes.White,r); g.FillRectangle(Brushes.AliceBlue,r.X,r.Y,r.Width,44); g.DrawRectangle(Pens.SlateGray,r.X,r.Y,r.Width,r.Height); g.DrawLine(Pens.SlateGray,r.X,r.Y+44,r.Right,r.Y+44);
            g.DrawString(c.Kind,body,Brushes.DimGray,r.X+8,r.Y+3); g.DrawString(c.Id,heading,Brushes.Black,r.X+8,r.Y+22);
            for(int i=0;i<c.Members.Count;i++) g.DrawString(c.Members[i],body,Brushes.Black,r.X+8,r.Y+49+i*20);
        }
    }
    protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.TranslateTransform(offset.X,offset.Y); e.Graphics.ScaleTransform(zoom,zoom); DrawDiagram(e.Graphics); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); if(e.Button==MouseButtons.Left){dragging=true;last=e.Location;Capture=true;} }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging=false;Capture=false; }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if(dragging){offset.X+=e.X-last.X;offset.Y+=e.Y-last.Y;last=e.Location;Invalidate();} }
    protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); float old=zoom;zoom=Math.Clamp(zoom*(e.Delta>0?1.15f:1/1.15f),0.2f,3f);offset=new(e.X-(e.X-offset.X)*zoom/old,e.Y-(e.Y-offset.Y)*zoom/old);Invalidate(); }
    public void Export(string path)
    {
        using var probe=new Bitmap(1,1); using var pg=Graphics.FromImage(probe); var size=LayoutDiagram(pg);
        if(size.Width>12000||size.Height>12000) throw new InvalidOperationException("Діаграма завелика для PNG.");
        using var bitmap=new Bitmap((int)Math.Ceiling(size.Width),(int)Math.Ceiling(size.Height)); using var g=Graphics.FromImage(bitmap);g.Clear(Color.White);DrawDiagram(g);bitmap.Save(path,System.Drawing.Imaging.ImageFormat.Png);
    }
    protected override void Dispose(bool disposing) { if(disposing){heading.Dispose();body.Dispose();} base.Dispose(disposing); }
}
