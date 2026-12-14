using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace Orbit {
// A page boundary belongs to this edition / record, never to the shared catalog.
public sealed class TopicEnd {
    public string Id;
    public int Page;
}
public sealed class PageSchedule {
    public bool Manual;
    public string Direction;
    public List<string> Unread=new List<string>();
    public List<TopicEnd> Ends=new List<TopicEnd>();
    public PageSchedule Copy(){
        return new PageSchedule{Manual=Manual,Direction=Direction,Unread=Unread.ToList(),
            Ends=Ends.Select(x=>new TopicEnd{Id=x.Id,Page=x.Page}).ToList()};
    }
    public bool Same(PageSchedule other){
        return other!=null&&Manual==other.Manual&&Direction==other.Direction&&
            new HashSet<string>(Unread).SetEquals(other.Unread)&&Ends.Count==other.Ends.Count&&
            Ends.All(x=>other.Ends.Any(y=>x.Id==y.Id&&x.Page==y.Page));
    }
}
public partial class Entry {
    public PageSchedule Schedule;
    public List<string> BookIds=new List<string>();
    public bool SyncDirection;
    public bool ShouldSerializeBookIds(){return IsReadingPlan;}
    public bool ShouldSerializeSyncDirection(){return IsReadingPlan;}
    public bool IsReadingPlan {get{return BookIds.Count!=0;}}
    public bool TracksTopics {get{return IsTextbook||Schedule!=null;}}
    internal bool AllCovered;
    internal Entry CopyForEdit(){
        var copy=(Entry)MemberwiseClone();
        copy.Topics=Topics.ToList();copy.BookIds=BookIds.ToList();
        copy.ReadTopics=ReadTopics.ToList();copy.Schedule=Schedule==null?null:Schedule.Copy();
        return copy;
    }
    internal bool SameChecks(Entry previous){
        return previous.TextbookId==TextbookId&&previous.Topics.SequenceEqual(Topics)&&
            new HashSet<string>(previous.ReadTopics).SetEquals(ReadTopics)&&
            (Schedule==null?previous.Schedule==null:Schedule.Same(previous.Schedule));
    }
    // In the absence of chapter metadata divide the edition in order, rounding
    // up. A direction is a completion rule, never an early chapter.
    public int EndPage(string id){
        if(Schedule==null||Total<=0||id==Schedule.Direction)return Total;
        var end=Schedule.Ends.FirstOrDefault(x=>x.Id==id);
        if(end!=null)return end.Page;
        int count=Topics.Count-(Schedule.Direction==null?0:1);
        int index=Topics.IndexOf(id)+1;
        if(Schedule.Direction!=null&&Topics.IndexOf(Schedule.Direction)<index)index--;
        return count<=0?Total:(int)Math.Ceiling((double)Total*index/count);
    }
    // Interpolate just the segment currently being read. Corrected endpoints
    // can be entered in any order. A manual override takes precedence.
    internal double SegmentProgress(string id){
        if(State==0||Total<=0||Page<=0||Schedule.Manual||Schedule.Unread.Contains(id)||
            id==Schedule.Direction||!Topics.Contains(id))return 0;
        int end=EndPage(id);
        if(end<=Page)return 0;
        int start=0,index=0;
        int count=Topics.Count-(Schedule.Direction==null?0:1);
        foreach(string other in Topics){
            if(other==Schedule.Direction)continue;
            index++;
            if(other==id)continue;
            var custom=Schedule.Ends.FirstOrDefault(x=>x.Id==other);
            int previous=custom==null?(int)Math.Ceiling((double)Total*index/count):custom.Page;
            if(previous<end&&previous>start)start=previous;
            if(start>=Page)return 0;
        }
        return (double)(Page-start)/(end-start);
    }
    internal bool ScheduledDone(string id){
        if(Schedule.Unread.Contains(id))return false;
        if(id==Schedule.Direction)
            return Finished&&Topics.Where(x=>x!=id).All(ScheduledDone)&&(!Schedule.Manual||ReadTopics.Contains(id));
        return ReadTopics.Contains(id)||(!Schedule.Manual&&(Total>0?Page>=EndPage(id):Finished));
    }
    internal void SetCheck(string id,bool value){
        ReadTopics.Remove(id);Schedule.Unread.Remove(id);
        if(value)ReadTopics.Add(id);
        else if(!Schedule.Manual)Schedule.Unread.Add(id);
    }
    internal void ChangeMode(bool manual){
        if(Schedule.Manual==manual)return;
        if(manual)ReadTopics=Topics.Where(TopicDone).ToList();
        else ReadTopics.Clear();
        Schedule.Unread.Clear();Schedule.Manual=manual;
    }
}
public partial class Model {
    readonly Dictionary<string,List<Entry>> readingPlans=new Dictionary<string,List<Entry>>();
    internal List<Entry> BooksFor(Entry plan){return readingPlans[plan.Id];}
    internal bool InPlan(Entry book){return readingPlans.Values.Any(books=>books.Contains(book));}
    internal static void RemoveEntry(Library data,Entry entry){
        data.Entries.RemoveAll(b=>b.Id==entry.Id);
        // Unlink, leaving other books (including shared ones) intact.
        for(int i=data.Entries.Count-1;i>=0;i--){
            var plan=data.Entries[i];
            if(!plan.BookIds.Contains(entry.Id))continue;
            var copy=plan.CopyForEdit();
            copy.BookIds.RemoveAll(id=>id==entry.Id);
            if(copy.BookIds.Count==0)data.Entries.RemoveAt(i);
            else data.Entries[i]=copy;
        }
    }
    void BindReadingPlans(){
        if(!Data.Entries.Any(e=>e.IsReadingPlan))return;
        var byId=Data.Entries.Where(e=>!e.IsReadingPlan&&e.Kind=="书籍").ToDictionary(e=>e.Id);
        for(int i=0;i<Data.Entries.Count;i++){
            var entry=Data.Entries[i];
            if(!entry.IsReadingPlan)continue;
            var plan=entry.CopyForEdit();
            plan.BookIds=plan.BookIds.Distinct().ToList();
            if(plan.BookIds.Any(id=>!byId.ContainsKey(id)))throw new InvalidDataException("书单中的书籍已缺失，请检查学习档案。");
            var books=plan.BookIds.Select(id=>byId[id]).ToList();
            if(books.Any(b=>b.Total<=0))throw new InvalidDataException("请填写书单中每本书的总页数。");
            plan.Kind="阅读计划";
            plan.Total=books.Sum(b=>b.Total);
            plan.Page=books.Sum(b=>b.State==0?0:b.Page);
            plan.State=books.All(b=>b.Finished)?2:books.Any(b=>b.State!=0)?1:0;
            plan.AllCovered=books.All(b=>b.Topics.Count!=0&&b.ReadCount==b.Topics.Count);
            if(plan.Topics.Count!=1||Index[plan.Topics[0]].Scope==null)plan.SyncDirection=false;
            readingPlans.Add(plan.Id,books);
            Data.Entries[i]=plan;
        }
    }
    // A finished book can appear on the completed shelf while its plan is
    // active. Within a shelf it never appears twice as a top-level record.
    internal List<Entry> Shelf(int state){
        var visible=Data.Entries.Where(e=>e.State==state).ToList();
        if(readingPlans.Count==0)return visible;
        var nested=new HashSet<string>(visible.SelectMany(e=>e.BookIds));
        return visible.Where(e=>!nested.Contains(e.Id)).ToList();
    }
    internal IEnumerable<Entry> ExpandBooks(IEnumerable<Entry> rows){
        return rows.SelectMany(e=>e.IsReadingPlan?BooksFor(e).AsEnumerable():new[]{e}).Distinct();
    }
    internal void SetScope(Entry book,IEnumerable<string> scope){
        var ids=scope.Distinct().ToList();
        book.Topics=book.Topics.Intersect(ids).Union(ids).ToList();
        book.ReadTopics=book.ReadTopics.Intersect(ids).ToList();
        if(book.Schedule==null)return;
        book.Schedule.Direction=book.Topics.FirstOrDefault(id=>Index[id].Scope!=null);
        book.Schedule.Ends.RemoveAll(x=>!ids.Contains(x.Id)||x.Id==book.Schedule.Direction);
        book.Schedule.Unread.RemoveAll(id=>!ids.Contains(id));
    }
}
}
