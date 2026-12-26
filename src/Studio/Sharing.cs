using System;
using System.Linq;
using System.Collections.Generic;
namespace Orbit {
internal sealed partial class Workspace {
    Profile Owner(Model m){return Profiles.First(p=>p.M==m);}
    void Visit(Model model,Topic topic){
        var i=Profiles.IndexOf(Owner(model));
        Open(topic.Name,()=>{
            var m=Profiles[i].M;
            if(!m.Index.ContainsKey(topic.Id)){Help("该条目已更新");return;}
            var t=m.Index[topic.Id];
            Header(Profiles[i].Name,Tag(t.Area+"   /   L"+t.Level));
            Row(T(t.Outcome));
            Card(T(m.Status(t)),Tag("本地学习  "+Model.Percent(m.LocalProgress(t))),Tag("证据  "+Model.Percent(m.EvidenceFor(t).Value)));
            foreach(var e in m.For(t))Row(T(e.Title),Tag(e.Page+" / "+e.Total+" "+e.Unit));
            Row(B("进入此学科",()=>SwitchTo(i),"main"));
        });
    }
    void Sharing(Topic focus=null){
        Open("跨学科同步",()=>{
            if(syncError!=null){Card(T("同步已暂停，原文件已保护。请检查 cross-subject.xml 和备份。"+syncError));return;}
            var all=links.Connections;
            Header(sharing.Paused?"学科同步已暂停":"本地知识共享",B(sharing.Paused?"恢复同步":"暂停同步",()=>Sync(d=>d.Paused=!d.Paused)),
                B("添加关联",AddLink,"main"),B("自定义关联  "+sharing.Links.Count,ManualLinks));
            foreach(var p in Profiles){
                var incoming=all.Where(c=>c.Destination==p.M&&!c.Disabled).ToList();
                Card(T(p.Name),Tag(incoming.Count+" 条接收关联",168),Small(sharing.Paused?"已暂停":incoming.Count(c=>c.Completed)+" 项等效达标    /    "+incoming.Count(c=>c.Familiarity>0||c.Coverage>0)+" 条有进度"),
                    B("只看接收",()=>{Set("to",(Profiles.IndexOf(p)+1).ToString());Set("from","0");Restart();}));
            }
            var names=Profiles.Select(x=>x.Name).ToArray();
            Search("搜索关联和知识点",Filter("from","",new[]{"全部来源"}.Concat(names).ToArray()),Filter("to","",new[]{"全部接收"}.Concat(names).ToArray()));
            Row(Filter("kind","",new[]{"全部类型","同一知识","组合覆盖","概览参考","辅助基础"}),
                Filter("status","",new[]{"全部状态","有进度","已同步完成","未开始","已停用","自定义","有评估证据"}),Small("仅在本机共享学习证据，不会复制笔记或书籍。"));
            int a=Num("from"),b=Num("to"),kind=Num("kind"),state=Num("status");
            var list=all.Where(c=>(focus==null||c.Destination==M&&c.Target.Id==focus.Id||c.Source==M&&c.Inputs.Any(t=>t.Id==focus.Id))&&
                (a==0||c.Source==Profiles[a-1].M)&&(b==0||c.Destination==Profiles[b-1].M)&&(kind==0||(int)c.Kind==kind-1)&&
                (state==0||state==1&&!c.Disabled&&(c.Coverage>0||c.Familiarity>0)||state==2&&!c.Disabled&&c.Completed||state==3&&!c.Disabled&&c.Coverage==0&&c.Familiarity==0||
                 state==4&&c.Disabled||state==5&&c.Manual!=null||state==6&&!c.Disabled&&!sharing.Paused&&c.Evidence>0)&&Has(c.Target.Name+" "+U.Join(c.Inputs.Select(x=>x.Name)),Get("q")))
                .OrderByDescending(c=>!c.Disabled&&c.Completed).ThenByDescending(c=>c.Coverage+c.Familiarity).ToList();
            foreach(var c in Page(list,9)){
                var from=Owner(c.Source);var to=Owner(c.Destination);string rule=c.Rule;
                Card(T(from.Name+"    →    "+to.Name+"\n"+U.Short(U.Join(c.Inputs.Select(t=>t.Name)),38)+"    →    "+c.Target.Name),
                    Tag(c.Label+"\n"+(c.Disabled?"已停用":sharing.Paused?"暂停中":c.Completed?"已达标":Model.Percent(Math.Max(c.Coverage,c.Familiarity))),129),
                    B("贡献详情",()=>ConnectionDetails(c)),B(c.Disabled?"启用":"停用",()=>Sync(d=>{if(c.Disabled)d.Disabled.RemoveAll(x=>x==rule);else d.Disabled.Add(rule);})));
            }
        },104,focus==null?"SYNC    /    查看知识证据从哪些学科传入，以及如何影响推荐":focus.Name);
    }
    void ConnectionDetails(Connection c){
        Open("贡献详情",()=>{
            Header(c.Label,Tag(c.Disabled?"停用":sharing.Paused?"暂停中":"已启用"));
            Row(T("覆盖    "+Model.Percent(c.Coverage)+"    /    证据    "+Model.Percent(c.Evidence)+"    /    熟悉度    "+Model.Percent(c.Familiarity)));
            Help("同一知识或满足全部条件的组合覆盖可同步完成。概览和基础关联只提供学习参考，不替代必要先修。");
            Row(Tag("来源学科   /   "+Owner(c.Source).Name));
            foreach(var t in c.Inputs)Card(T(t.Name),Small(c.Source.Status(t)),B("查看来源记录",()=>Visit(c.Source,t)));
            Row(Tag("接收学科   /   "+Owner(c.Destination).Name));
            Card(T(c.Target.Name),Small(c.Destination.Status(c.Target)),B("查看接收记录",()=>Visit(c.Destination,c.Target)));
        });
    }
    void ManualLinks(){
        Open("自定义关联",()=>{
            foreach(var link in Page(sharing.Links,10)){
                var a=Profiles.FirstOrDefault(p=>p.Key==link.From);var b=Profiles.FirstOrDefault(p=>p.Key==link.To);
                string name=a==null||b==null||!a.M.Index.ContainsKey(link.FromId)||!b.M.Index.ContainsKey(link.ToId)?"来源或接收内容不可用":
                    a.M.Index[link.FromId].Name+"    →    "+b.M.Index[link.ToId].Name;
                Card(T(name),Tag(link.Equivalent?"双向等价":"辅助基础",179),
                    B("移除",()=>Confirm("移除关联","书籍、笔记和自测记录均保留。",()=>{
                        var disabled=links.Connections.Where(x=>x.Manual==link).Select(x=>x.Rule).ToArray();
                        Sync(d=>{d.Links.Remove(link);d.Disabled.RemoveAll(disabled.Contains);});
                    }),"warn"));
            }
        });
    }
    void AddLink(){
        Profile from=P,to=Profiles.First(x=>x!=P);
        Topic a=null,b=null;
        Open("添加跨学科关联",()=>{
            var names=Profiles.Select(p=>p.Name).ToList();
            Row(Tag("来源",87),B(from.Name,()=>Choose("来源学科",names,Profiles.IndexOf(from),i=>{a=null;from=Profiles[i];})),T(a==null?"尚未选择":a.Name),B("选择来源知识点",()=>Pick("来源知识点",t=>a=t,from.M)));
            Row(Tag("接收",87),B(to.Name,()=>Choose("接收学科",names,Profiles.IndexOf(to),i=>{b=null;to=Profiles[i];})),T(b==null?"尚未选择":b.Name),B("选择接收知识点",()=>Pick("接收知识点",t=>b=t,to.M)));
            Row(Switch("双向等价","same"),T("默认仅作为单向辅助基础。只在考核目标相同时开启双向等价。"));
            Row(Go("保存关联",()=>{
                Require(a!=null&&b!=null&&from!=to,"请从两个不同的学科选择知识点");
                Require(a.PaperId==null&&b.PaperId==null&&!links.Linked(from.M,a,to.M,b),"请选用未关联的常规知识点");
                Sync(d=>d.Links.Add(new SubjectLink{From=from.Key,To=to.Key,FromId=a.Id,ToId=b.Id,Equivalent=Flag("same")}));Back();
            }));
        },104,"SYNC    /    自定义知识映射",true);
    }
}
}
