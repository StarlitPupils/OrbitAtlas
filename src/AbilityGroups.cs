using System;
using System.Collections.Generic;
using System.Linq;

namespace Orbit {
public partial class Model {
    public const int MaxAbilityAxes=8;

    // Branch membership stays in the curriculum. Grouping only builds a view
    // over those branches, with the same topic evidence as the ungrouped view.
    public List<AbilityAxis> AbilityAxes(string area=null){
        bool overview=area==null;
        var topics=Topics.Where(t=>overview||t.Area==area).ToLookup(t=>overview?t.Area:t.Branch);
        var names=overview?Areas:topics.Select(g=>g.Key).ToArray();
        var axes=names.Select(name=>Axis(name,topics[name].ToList())).ToList();
        if(axes.Count<=MaxAbilityAxes)return axes;

        Func<string,List<AbilityAxis>,AbilityAxis> combine=(name,children)=>{
            // Compressed branch scores cannot be averaged. Reassess the union
            // once. Only the subject overview gives equal weight to each area.
            var a=overview?CombineAxes(children):Assess(children.SelectMany(c=>c.Leaves()).SelectMany(c=>topics[c.Name]));
            a.Name=name;a.Children.AddRange(children);
            return a;
        };
        string unit=overview?"维度":"分支";
        var families=overview||Data.Custom?new Dictionary<string,string>():AbilityFamilies(area);
        var buckets=axes.GroupBy(axis=>{
            string family;
            if(!families.TryGetValue(axis.Name,out family)){
                if(!overview&&topics[axis.Name].Any(t=>!string.IsNullOrEmpty(t.PaperId)))family="前沿研读";
                else {
                    // Custom curricula can opt into named groups without XML changes.
                    int split=axis.Name.IndexOf(" / ",StringComparison.Ordinal);
                    if(split>0)family=axis.Name.Substring(0,split).Trim();
                }
            }
            return new {Family=family,Single=family==null?axis.Name:null};
        }).ToList();
        if(buckets.Count>1){
            axes=buckets.Select(bucket=>{
                if(bucket.Count()==1)return bucket.First();
                var name=bucket.Key.Family;
                if(names.Contains(name))name+=" · 分组";
                return combine(name,PackAxes(bucket.ToList(),unit,0,combine));
            }).ToList();
        }
        return PackAxes(axes,unit,0,combine);
    }

    // Order comes from the catalog, never from scores. Keep remainder groups
    // balanced and recursively bound the fan-out, even beyond 8 x 8 branches.
    static List<AbilityAxis> PackAxes(List<AbilityAxis> axes,string unit,int offset,
                                     Func<string,List<AbilityAxis>,AbilityAxis> combine){
        if(axes.Count<=MaxAbilityAxes)return axes;
        int count=Math.Min(MaxAbilityAxes,(int)Math.Ceiling(Math.Sqrt(axes.Count)));
        var groups=new List<AbilityAxis>();
        for(int i=0;i<count;i++){
            int start=i*axes.Count/count,end=(i+1)*axes.Count/count;
            string name=unit+" "+(offset+start+1).ToString("00")+"–"+(offset+end).ToString("00");
            var children=PackAxes(axes.GetRange(start,end-start),unit,offset+start,combine);
            groups.Add(combine(name,children));
        }
        return groups;
    }

    // Identify related curriculum branches by stable topic IDs. A shared
    // topic such as RPC remains in its home area even when used by Android.
    Dictionary<string,string> AbilityFamilies(string area){
        var labels=new Dictionary<string,string>();
        Action<string,string> link=(label,ids)=>{
            foreach(string id in ids.Split(',')){
                Topic t;
                if(Index.TryGetValue(id,out t)&&t.Area==area)labels[t.Branch]=label;
            }
        };
        if(Data.IsMath){
            link("微分方程与动力系统","m_ode,m_pde");
            link("随机过程与分析","m_probmeasure,m_poisson");
        }else if(Data.IsPhysics){
            link("流体与复杂流动","p_pressure,p_surface");
            link("几何与波动光学","p_ray,p_interf");
            link("热力学与相平衡","p_temp,p_free");
            link("量子基础与形式体系","p_photon,p_ket");
            link("晶体与晶格","p_lattice,p_bond");
            link("场论基础","p_field,p_canonical");
            link("相对论","p_light,p_equivalence");
            link("测量与实验技术","p_observe,p_sampling");
        }else{
            link("算法与图计算","ds,spectrum");
            link("数值与科学计算","linear,numint");
            link("语言与编译","types,interp");
            link("工程与验证","req,formal,artifact");
            link("平台与信息系统","web,is");
            link("机器学习与统计推断","ml,calibration");
            link("基础模型与评测","data,tokenstudy");
            Topic android;
            if(Index.TryGetValue(AndroidDirectionId,out android)&&android.Area==area&&android.Scope!=null)
                foreach(var t in android.Scope.Members.Concat(new[]{android}).Where(t=>t.Area==area))
                    labels[t.Branch]="Android 开发";
        }
        return labels;
    }
}
}
