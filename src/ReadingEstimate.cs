using System;
using System.Globalization;

namespace Orbit {
// Derived from the book's own page history. Never persist a prediction or
// mix a plan's aggregate pages with its individual books.
public sealed class ReadingEstimate {
    const int MaxIntervals=8;
    public long? Hours {get;private set;}
    public DateTime? FinishUtc {get;private set;}
    public int PagesRead {get;private set;}
    public double ElapsedHours {get;private set;}
    public string Duration {get;private set;}
    public string Timing {get;private set;}
    public string Summary {get{return Duration+"  ·  "+Timing;}}

    ReadingEstimate(){}
    public static string DaysHours(long hours){
        if(hours<0)throw new ArgumentOutOfRangeException("hours");
        return (hours/24)+" 天 "+(hours%24)+" 小时";
    }
    static ReadingEstimate Waiting(bool hasStart){
        return new ReadingEstimate{Duration="暂无估算",
            Timing=hasStart?"下次增加页码后显示读完时间":"请在不同时间记录两次页码"};
    }
    // A preview is one hypothetical update. Opening the editor, changing
    // checkboxes or re-saving the same page must not move the finish date.
    public static ReadingEstimate For(Entry book,DateTime nowUtc,int? previewPage=null){
        if(book.IsReadingPlan||book.Kind!="书籍"||book.State==0||book.Total<=0)return null;
        int page=previewPage??book.Page;
        if(page<0||page>book.Total)return null;
        if(page==book.Total)return new ReadingEstimate{Hours=0,Duration="已读完",Timing="剩余 "+DaysHours(0)};

        int firstPage=page,steps=0;
        DateTime first=page!=book.Page?nowUtc:DateTime.MinValue,last=first;
        // Walk backwards to the beginning of the current uninterrupted run.
        // Equal-page logs refer to the earliest time that page was reached.
        for(int i=book.History.Count-1;i>=0;i--){
            var h=book.History[i];
            if(h==null||h.State==0||h.Unit!="页"||h.Total!=book.Total||h.Page<0||h.Page>firstPage)break;
            DateTime time=h.Utc.Kind==DateTimeKind.Local?h.Utc.ToUniversalTime():DateTime.SpecifyKind(h.Utc,DateTimeKind.Utc);
            if(time==DateTime.MinValue||time>nowUtc)break;
            if(first!=DateTime.MinValue&&time>first)break;
            if(h.Page<firstPage){
                if(first==DateTime.MinValue||time==first||steps==MaxIntervals)break;
                steps++;firstPage=h.Page;
            }
            first=time;
            if(steps==0)last=time;
        }
        if(steps==0)return Waiting(first!=DateTime.MinValue);

        // Weight each interval by the elapsed time, including pauses between
        // updates. Round only the displayed duration, never the finish time.
        int pages=page-firstPage;
        decimal ticks=(decimal)(last-first).Ticks*(book.Total-page)/pages;
        if(ticks>DateTime.MaxValue.Ticks-last.Ticks)return Waiting(true);
        DateTime finish=last.AddTicks((long)decimal.Ceiling(ticks));
        long hours=(long)decimal.Ceiling(ticks/TimeSpan.TicksPerHour);
        string local=finish.ToLocalTime().ToString("yyyy-MM-dd HH 时",CultureInfo.InvariantCulture);
        return new ReadingEstimate{
            Hours=hours,FinishUtc=finish,PagesRead=pages,ElapsedHours=(last-first).TotalHours,
            Duration="预计还需 "+DaysHours(hours),
            Timing=finish<nowUtc?"原预计 "+local+" 读完，请更新页码":"读完时间  "+local
        };
    }
    internal string Basis {
        get{
            if(PagesRead==0)return "";
            double speed=PagesRead/ElapsedHours;
            string span=ElapsedHours<1?"不足 1 小时":ElapsedHours.ToString("0.#")+" 小时";
            return "记录跨度 "+span+"    ·    期间读了 "+PagesRead+" 页    ·    平均 "+(speed<.01?"不足 0.01":speed.ToString("0.##"))+" 页/小时";
        }
    }
    internal static readonly string Method="取最近 "+MaxIntervals+" 次页码增加的记录，不足时按现有记录计算。平均速度包含休息时间。剩余用时向上取整到小时，读完时间从最后一次页码变化算起。";
}
}
