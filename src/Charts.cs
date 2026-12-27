using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
#if !STUDIO
using System.Windows.Controls;
using System.Windows.Media;
#endif
using System.Xml.Linq;

namespace Orbit {
internal class Plot {
    internal readonly XElement Svg;
    static readonly XNamespace Ns="http://www.w3.org/2000/svg";
#if STUDIO
    public Plot(double w,double h){
        Svg=new XElement(Ns+"svg",new XAttribute("width",w),new XAttribute("height",h),new XAttribute("viewBox","0 0 "+N(w)+" "+N(h)),
            new XAttribute("font-family","Microsoft YaHei UI, Noto Sans CJK SC, sans-serif"));
    }
#else
    readonly DrawingContext dc;
    public Plot(double w,double h,DrawingContext drawing=null){
        dc=drawing;
        if(dc==null)Svg=new XElement(Ns+"svg",new XAttribute("width",w),new XAttribute("height",h),new XAttribute("viewBox","0 0 "+N(w)+" "+N(h)),
            new XAttribute("font-family","Microsoft YaHei UI, Noto Sans CJK SC, sans-serif"));
    }
#endif
    static string N(double n){return n.ToString("0.##",CultureInfo.InvariantCulture);}
    void Add(string element,params object[] args){Svg.Add(new XElement(Ns+element,args));}
    static XAttribute A(string name,object value){return new XAttribute(name,value);}
    public void Rect(double x,double y,double w,double h,string color,double radius=0){
#if !STUDIO
        if(dc!=null)dc.DrawRoundedRectangle(U.B(color),null,new Rect(x,y,w,h),radius,radius);
        else
#endif
        Add("rect",A("x",x),A("y",y),A("width",w),A("height",h),A("rx",radius),A("fill",color));
    }
    public void Line(double x,double y,double x2,double y2,string color,double sw=1){
#if !STUDIO
        if(dc!=null)dc.DrawLine(new Pen(U.B(color),sw),new Point(x,y),new Point(x2,y2));
        else
#endif
        Add("line",A("x1",x),A("y1",y),A("x2",x2),A("y2",y2),A("stroke",color),A("stroke-width",sw));
    }
    public void Dot(Point p,double r,string color){
#if !STUDIO
        if(dc!=null)dc.DrawEllipse(U.B(color),null,p,r,r);
        else
#endif
        Add("circle",A("cx",p.X),A("cy",p.Y),A("r",r),A("fill",color));
    }
    public void Curve(double x,double y,double endX,double endY,string color,bool dashed){
        double middle=(x+endX)/2;
        Add("path",A("d","M "+N(x)+" "+N(y)+" C "+N(middle)+" "+N(y)+" "+N(middle)+" "+N(endY)+" "+N(endX)+" "+N(endY)),
            A("fill","none"),A("stroke",color),A("stroke-width",1.6),A("stroke-dasharray",dashed?"5 4":"none"));
    }
    public void Polygon(Point[] pts,string stroke,string fill="none",double sw=1,double opacity=1){
#if !STUDIO
        if(dc!=null){
            var shape=new StreamGeometry();
            using(var c=shape.Open()){c.BeginFigure(pts[0],fill!="none",true);c.PolyLineTo(pts.Skip(1).ToList(),true,true);}
            Brush brush=null;if(fill!="none"){brush=U.B(fill).Clone();brush.Opacity=opacity;}
            dc.DrawGeometry(brush,new Pen(U.B(stroke),sw),shape);
        } else
#endif
        Add("polygon",A("points",string.Join(" ",pts.Select(p=>N(p.X)+","+N(p.Y)))),A("stroke",stroke),A("fill",fill),A("fill-opacity",opacity),A("stroke-width",sw));
    }
    public void Text(double x,double y,string value,double size=14,string color=U.Ink,string anchor="start",bool bold=false){
#if !STUDIO
        if(dc!=null){
            var f=new FormattedText(value,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,bold?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal),size,U.B(color),1.0);
            dc.DrawText(f,new Point(x-(anchor=="middle"?f.Width/2:anchor=="end"?f.Width:0),y));
        } else
#endif
        Add("text",A("x",x),A("y",y+size),A("font-size",size),A("fill",color),A("text-anchor",anchor),A("font-weight",bold?"600":"400"),value);
    }
    public void Header(string name,string subject,double w){
        Rect(0,0,w,95,"#16282B");Rect(24,23,4,46,U.Mint,2);
        Text(42,14,name,25,U.Ink,"start",true);
        Text(42,56,subject+"  ·  OrbitAtlas  ·  "+DateTime.Now.ToString("yyyy-MM-dd HH:mm"),13,U.Soft);
    }
    public void Save(string path){
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            new XDocument(new XDeclaration("1.0","utf-8","yes"),Svg).Save(stream);
    }
}
internal static class Charts {
    public static Plot Recommendations(Model m,List<Direction> board,bool normalized){
        const int width=1140;
        double y=149;
        var rhythm=m.Planner.Rhythm;
        var p=new Plot(width,y+board.Count*120+76);
        p.Rect(0,0,width,y+board.Count*120+76,U.Bg);
        var goal=m.Planner.FocusId;
        p.Header("下一步推荐  ·  "+(normalized?"归一化百分比":"独立推荐度"),m.Data.Name+(rhythm.Personal?"   ·   自定权重":"   ·   默认权重"),width);
        p.Text(32,108,goal==null?"尚未指定目标":"当前目标  ·  "+U.Short(m.Index[goal].Name,46),15,U.Ink);
        p.Text(882,108,"基础",13,U.Soft);p.Text(997,108,goal==null?"当前":"目标加权",13,U.Soft);
        foreach(var d in board){
            var color=d.Ready?(normalized?U.Lilac:U.Mint):U.Gold;
            p.Line(30,y-6,width-30,y-6,U.Edge);
            p.Text(32,y,U.Short(d.Target.Name,42),17,U.Ink,"start",true);
            p.Text(32,y+28,d.Target.Area+"    ·    "+U.Short(d.Target.Branch,25)+"    ·    L"+d.Target.Level,13,U.Soft);
            p.Text(32,y+51,d.Ready?"先修已就绪":"待补 "+d.Missing.Count+" 项，先学 "+U.Short(d.FirstStep.Name,50),13,color);
            p.Text(882,y,d.Percent(normalized,false),17,U.Soft);p.Text(997,y,d.Percent(normalized,true),17,color);
            p.Rect(882,y+40,208,5,U.Edge,2);p.Rect(882,y+40,208*(normalized?d.AfterTenths/1000.0:d.PlanFit/100),5,color,2);
            var book=ReadingList.For(m,d.Target).First();
            p.Text(32,y+76,ReadingList.Label(book,d.Target)+"   "+U.Short(book.Title,62)+"   ·   "+U.Short(book.Authors,28),13,U.Aqua);
            y+=120;
        }
        string settings=string.Join("    ",StudyRhythm.Labels.Select((label,i)=>label+" "+rhythm.Weights[i]+"%"));
        p.Text(32,y,settings+"    ·    近期记录半衰期 "+rhythm.HalfLife+" 天",13,U.Aqua);
        p.Text(32,y+26,normalized?"按本组候选归一化，每列合计 100.0%。":"各项独立计算，100% 为最高推荐。数值表示优先级，不代表成功概率。",13,U.Muted);
        return p;
    }
    sealed class AssessmentPanel {
        internal string Path;
        internal AbilityAxis Summary;
        internal RadarChart Chart;
        internal double Height {get{return Chart.Height+111+Chart.Axes.Count*36;}}
    }
    static IEnumerable<AssessmentPanel> AssessmentPanels(List<AbilityAxis> axes,AbilityAxis summary,bool detail,string path){
        yield return new AssessmentPanel{Path=path,Summary=summary,Chart=new RadarChart(axes,detail)};
        foreach(var a in axes.Where(a=>a.IsGroup)){
            string child=path.Length==0?a.Name:path+"  /  "+a.Name;
            foreach(var section in AssessmentPanels(a.Children,a,detail,child))yield return section;
        }
    }
    public static Plot Assessment(Model m,string area=null){
        bool detail=area!=null;
        var axes=m.AbilityAxes(area);
        var total=detail?m.Assess(m.Topics.Where(t=>t.Area==area)):m.Overall(axes);
        var panels=AssessmentPanels(axes,total,detail,"").ToList();
        double extra=Math.Max(0,panels.SelectMany(b=>b.Chart.Axes).Select(t=>t.Name.Length*14-224).DefaultIfEmpty().Max());
        double width=Math.Max(1240+extra,panels.Max(b=>b.Path.Length*16+120));
        double band=panels.Count>1?44:0;
        double top=105,height=top+panels.Sum(b=>b.Height+band);
        var p=new Plot(width,height);p.Rect(0,0,width,height,U.Bg);
        p.Header(detail?area+" · 分支能力图":"专业能力图谱",m.Data.Name,width);
        foreach(var panel in panels){
            if(band>0){
                p.Rect(24,top,width-48,36,U.Surface,5);
                p.Text(38,top+7,panel.Path.Length==0?(detail?"分支总览":"维度总览"):panel.Path,16,U.Aqua,"start",true);
                top+=band;
            }
            panel.Chart.Draw(p,width/2,top+panel.Chart.Height/2);
            DrawAssessmentTable(p,panel,detail,width,extra,top+panel.Chart.Height);
            top+=panel.Height;
        }
        return p;
    }
    static void DrawAssessmentTable(Plot p,AssessmentPanel panel,bool detail,double width,double extra,double tableY){
        var axes=panel.Chart.Axes;
        p.Text(30,tableY,axes.Any(a=>a.IsGroup)?"能力分组与分支":detail?"知识分支":"维度",14,U.Soft);p.Text(274+extra,tableY,"能力分 / 100",14,U.Soft);
        p.Text(400+extra,tableY,"记录估分",14,U.Soft);p.Text(510+extra,tableY,"已学知识点",14,U.Soft);
        p.Text(643+extra,tableY,"自测覆盖",14,U.Soft);p.Text(757+extra,tableY,"跨日复测",14,U.Soft);
        p.Text(855+extra,tableY,"先修缺口",14,U.Soft);p.Text(953+extra,tableY,"依据",14,U.Soft);
        p.Text(1090+extra,tableY,"计分覆盖",14,U.Aqua);
        double y=tableY+36;
        foreach(var a in axes){
            p.Line(28,y-5,width-32,y-5,U.Edge);p.Text(30,y,a.Name,14,a.IsGroup?U.Aqua:U.Ink);p.Text(274+extra,y,Model.Points(a.Score),16,U.Mint);
            p.Text(400+extra,y,Model.Points(a.Estimate));p.Text(510+extra,y,a.Completed+" / "+a.Total);
            p.Text(643+extra,y,a.Practiced+" / "+a.Total);p.Text(757+extra,y,a.Repeated.ToString());p.Text(855+extra,y,a.Gaps.ToString());
            p.Text(953+extra,y,a.Calibrated>0?"同题校准 "+a.Calibrated+" 项":"学习记录估算",13,U.Soft);
            p.Text(1090+extra,y,AssessmentFormat.Percent(a.SampleCoverage),13,U.Aqua);y+=36;
        }
        var total=panel.Summary;
        string score=(panel.Path.Length>0?"分组能力分 ":detail?"维度能力分 ":"综合分 ")+Model.Points(total.Score);
        p.Text(30,y+3,score+" / 100    ·    多教材增益 "+total.Supplemented+" 项    ·    先修折减 "+total.Discounted+" 项    ·    跨学科计分 "+
            total.Shared+" 项    ·    100 分参照 "+Measure.Standard,13,U.Soft);
        string basis=!detail&&panel.Path.Length==0?"阅读 "+Model.Points(total.ReadingPoints)+" 分  +  知识 "+Model.Points(total.KnowledgePoints)+" 分":"按知识点的加权证据计分";
        p.Text(30,y+30,"自测计分覆盖   "+AssessmentFormat.Percent(total.SampleCoverage)+"    ·    参与计分的自测知识点 "+total.Sampled+" 项    ·    "+basis,13,U.Aqua);
    }
    public static Plot Books(Model m,List<Entry> entries,int state) {
        var rows=entries.SelectMany(e=>new[]{e}.Concat(e.IsReadingPlan?m.BooksFor(e).AsEnumerable():Enumerable.Empty<Entry>())).ToList();
        int h=160+rows.Count*87;var p=new Plot(1000,h);p.Rect(0,0,1000,h,U.Bg);
        p.Header(Model.States[state]+(state==1?" · 进度图":" · 分类与难度"),m.Data.Name,1000);
        var books=m.ExpandBooks(entries).Where(e=>e.Kind=="书籍").ToList();long total=books.Sum(e=>(long)e.Total),pages=books.Sum(e=>(long)e.Page);
        p.Text(28,108,entries.Count+" 条记录    /    "+(state==1?"在读书籍 "+pages+" / "+total+" 页    ·    综合进度 "+Model.Percent(total==0?0:(double)pages/total):"难度由 L1 入门至 L5 研究级"),13,U.Soft);
        int y=149;
        foreach(var e in rows){
            p.Line(28,y,970,y,U.Edge);p.Text(30,y+8,U.Short(e.Title,35),16,U.Ink,"start",true);
            p.Text(30,y+38,U.Short(e.Category,22)+"   ·   "+e.Kind+"   ·   "+(e.Level>0?"L"+e.Level+" ":"")+Model.Levels[e.Level],12,U.Soft);
            if(state!=0&&e.Total>0){p.Rect(610,y+20,240,7,U.Edge,3);p.Rect(610,y+20,240*e.Progress,7,U.Mint,3);p.Text(959,y+6,Model.Percent(e.Progress),16,U.Mint,"end");
                p.Text(610,y+36,e.Page+" / "+e.Total+" "+e.Unit,12,U.Soft);}
            else {p.Text(600,y+12,state==0?"学习计划":"掌握证据",12,U.Muted);p.Text(600,y+36,U.Short(state==0?e.Plan:Model.Evidence[e.Evidence],23),13,U.Soft);}
            var estimate=ReadingEstimate.For(e,DateTime.UtcNow);
            if(estimate!=null){
                p.Text(959,y+36,estimate.Duration,12,U.Aqua,"end",true);
                p.Text(610,y+60,estimate.Timing,12,U.Soft);
            }
            var latest=e.History.LastOrDefault();
            if(e.IsReadingPlan)p.Text(30,y+60,"书单总进度    ·    "+e.BookIds.Count+" 本",12,U.Mint);
            else if(latest!=null)p.Text(30,y+60,"最近更新   "+latest.LocalTime,12,U.Muted);
            if(e.TracksTopics)p.Text(380,y+60,"教材已学   "+e.ReadCount+" / "+e.Topics.Count+" 项",12,U.Aqua);
            y+=87;
        }return p;
    }
    public static Plot Tree(Model m){
        return MindMap.Complete(m).Export("完整专业思维导图",m.Data.Name);
    }
    public static Plot Route(Model m,List<Topic> route,string title){
        int h=150+route.Count*70;var p=new Plot(1140,h);p.Rect(0,0,1140,h,U.Bg);p.Header(title,m.Data.Name,1140);
        p.Text(26,106,route.Count+" 个知识点    /    "+(title.Contains("待学")?"按难度排序":"当前筛选与排序"),13,U.Soft);
        int y=148;
        for(int i=0;i<route.Count;i++){var t=route[i];p.Line(50,y+7,50,y+61,U.Edge);p.Dot(new Point(50,y+13),5,m.Active(t)?U.Aqua:U.Mint);
            p.Text(72,y,(i+1).ToString("000")+"   "+U.Short(t.Name,34),16);p.Text(700,y,t.Area+"   ·   "+t.StageName+"   ·   L"+t.Level+"   ·   "+m.Status(t),13,U.Soft);
            p.Text(72,y+27,"先修   "+(t.Needs.Count==0?"可直接开始":U.Short(U.Join(t.Needs.Select(id=>m.Index[id].Name)),79)),13,U.Muted);y+=70;
        }return p;
    }
}
}
