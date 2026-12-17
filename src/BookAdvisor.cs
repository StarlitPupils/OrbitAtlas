using System;
using System.Collections.Generic;
using System.Linq;

namespace Orbit {
// Title terms suggest a subject for cataloguing. Only explicitly linked topics
// contribute evidence to a learner's assessment.
internal static class BookAdvisor {
    static readonly string[] Rules={
        "算法导论,算法设计,introductiontoalgorithms|complex,alg,dp,galg",
        "数据结构,datastructures|ds,advds,complex",
        "离散数学,discretemathematics|logic,proof,graph",
        "线性代数,linearalgebra|linear",
        "概率论,概率统计,概率与统计|prob,stat",
        "数值分析,数值计算|numeric,linear",
        "计算理论,计算复杂性|automata,theory",
        "数字逻辑,数字电路|binary,fsm",
        "计算机组成,计算机体系结构,computerarchitecture|cpu,mem,pipe",
        "深入理解计算机系统,computersystemsaprogrammersperspective|cpu,mem,vm,os",
        "操作系统,operatingsystems|os,concur,vm,file",
        "计算机网络,computernetworking,computernetworks|net,transport,rout",
        "数据密集型应用,designingdataintensiveapplications,ddia|dstore,cons,ddb,crdt,transactions",
        "分布式系统概念与设计,distributedsystemsconceptsanddesign|dist,d_rpc,d_models,d_leader,cons,dstore,p2p,events,ddb",
        "android开发,android应用,androidprogramming,安卓开发,安卓应用|app_start,app_android,app_lifecycle",
        "jetpackcompose|app_compose,app_state",
        "kotlin|app_kotlin",
        "分布式算法,distributedalgorithms|d_leader,cons,d_limits,events",
        "分布式计算基础,distributedcomputingfundamentals|dist,d_leader,d_models,cons,d_limits",
        "编译原理,编译器,compilers|comp,compopt",
        "程序设计基础,编程入门,python编程从入门到实践|code,abstract,debug",
        "软件工程,softwareengineering|req,arch,testing",
        "信息系统分析|is,enterprise",
        "数据库,database|sql,schema,index,txn",
        "信息检索,informationretrieval|retrieval,vector",
        "数据挖掘,datamining|eda,mine",
        "机器学习,machinelearning,统计学习方法|ml,kernelml,eval",
        "深度学习,deeplearning|nn,rep",
        "强化学习,reinforcementlearning|rl,stoch",
        "人工智能现代方法,artificialintelligenceamodernapproach|search,know,pgm,plan",
        "计算机视觉,computervision|vision,vision3d",
        "自然语言处理,naturallanguageprocessing|nlp,langtask",
        "大语言模型,largelanguagemodel|att,pretrain,post",
        "机器人学,robotics|robot,control",
        "密码学,cryptography|cryptobasic,pki",
        "计算机图形学,computergraphics|geom,render",
        "人机交互,humancomputerinteraction|ui,ux,access",
        "软件测试|debug,testing"
    };
    static readonly string[] MathematicsRules={
        "数学分析,微积分,高等数学,calculus,principlesofmathematicalanalysis|limits,continuous,derivative,integral,series,multi,multiple",
        "线性代数,高等代数,linearalgebra|matrix,linear,det,eigen,inner,spectral",
        "抽象代数,近世代数,abstractalgebra|group,quotient,ring,poly,field,galois",
        "数理逻辑,数学逻辑,mathematicallogic|logic,syntax,deduct,compact,godel",
        "集合论,settheory|set,card,order,ordinal,choice,zfc",
        "证明的艺术,怎样解题,howtoproveit|logic,proof,writing",
        "范畴论,categorytheory|cat,functor,yoneda,limitcat,adjoint",
        "群论,grouptheory|group,quotient,action,sylow,solvable",
        "交换代数,commutativealgebra|ring,module,local,noether",
        "表示论,representationtheory|rep,character,lie,roots",
        "同调代数,homologicalalgebra|chain,exact,resolution,derived",
        "初等数论,elementarynumbertheory|integers,division,prime,congruence,euler,reciprocity",
        "代数数论,algebraicnumbertheory|alginteger,norm,dedekind,classgroup,ramify",
        "解析数论,analyticnumbertheory|arithfunc,dirichlet,zeta,lseries,sieve",
        "实分析,实变函数,测度论,realanalysis,measuretheory|sigma,measure,lebesgue,fubini,radon,lp",
        "复分析,复变函数,complexanalysis|complex,holomorphic,residue,conformal,analyticcont",
        "泛函分析,functionalanalysis|banach,hilbert,bounded,compactop",
        "傅里叶分析,调和分析,fourieranalysis|fourier,lp,transform,distribution,harmonic",
        "常微分方程,ordinarydifferentialequations|ode,odeexist,phase",
        "偏微分方程,partialdifferentialequations|pde,sobolev,pdeweak,nonlinear",
        "解析几何,analyticgeometry|coordinate,quadric,projectgeom",
        "微分几何,differentialgeometry|curve,surface,manifold,forms,riemann,curvature",
        "代数几何,algebraicgeometry|variety,sheaf,scheme,divisor",
        "拓扑学,点集拓扑,generaltopology|metric,topology,compactspace,productspace,separation",
        "代数拓扑,algebraictopology|paths,cover,simplicial,cohomology,homotopy",
        "概率论,概率与统计,probabilitytheory|events,conditional,variable,moment,joint,clt",
        "数理统计,统计学,mathematicalstatistics|sample,sampling,estimation,testing,regress",
        "随机过程,stochasticprocesses|markov,martingale,poisson,brownian",
        "随机分析,stochasticcalculus|brownian,ito,sde",
        "贝叶斯统计,bayesianstatistics|bayes,mcmc,hierarchy",
        "组合数学,组合学,combinatorics|count,inclusion,recurrence,generating,polya",
        "图论,graphtheory|graph,tree,planar,matching,flow",
        "离散数学,discretemathematics|logic,proof,set,relation,count,graph",
        "凸优化,convexoptimization|convex,unconstrained,dualopt,nonsmooth",
        "运筹学,operationsresearch|lpopt,integeropt,dp,flow,queue",
        "博弈论,gametheory|utility,game,minimax,mechanism",
        "计算方法,数值分析,数值计算,numericalanalysis|round,conditioning,root,interpolate,quadrature,lu",
        "数学建模,mathematicalmodeling|scale,model,regress,systems",
        "数学物理方程,equationsofmathematicalphysics|pde,fourier,potential",
        "金融数学,mathematicalfinance|binomial,pricing,riskmodel"
    };
    static readonly string[] PhysicsRules={
        "大学物理,普通物理,费曼物理学讲义,universityphysics,fundamentalsofphysics,feynmanlectures|motion,newton,work,mom,osc,charge,firstlaw,photon",
        "经典力学,理论力学,分析力学,classicalmechanics|newton,work,rotate,central,lagrange,hamilton,noether",
        "牛顿力学,力学基础,力学教程|motion,newton,work,mom,rotate,gravity",
        "振动与波,振动和波,wavesandoscillations|osc,damp,modes,wave,sound",
        "流体力学,fluidmechanics,fluiddynamics|pressure,flow,viscous,vortex,boundary,turbulence",
        "弹性力学,连续介质力学,continuummechanics|strain,stress,elastic,elasticwave,plate",
        "电磁学,电磁场,electricityandmagnetism,electromagnetism|charge,gauss,potential,ampere,faraday,maxwell",
        "电动力学,electrodynamics|gauss,laplace,maxwell,emwave,gauge,retard,radiation",
        "工程光学,物理光学,光学教程,principlesofoptics|ray,lens,interf,diffraction,polar,fourieropt",
        "光子学,激光原理,photonics|resonator,laser,fiber,nonlinear,photonic",
        "等离子体物理,plasmaphysics|plasma,vlasov,mhd",
        "热学,热力学,thermodynamics,thermalphysics|temp,gas,firstlaw,secondlaw,entropy,free,phaseeq",
        "统计物理,统计力学,statisticalphysics,statisticalmechanics|microstate,ensemble,boltz,partition,grand,fermi,bose",
        "量子力学,量子物理,quantummechanics,quantumphysics|wavefun,sch,well,qosc,operator,angular,spin,perturb",
        "量子光学,quantumoptics|qfield,rabi,cavity,openq",
        "量子信息,量子计算,quantumcomputation,quantuminformation|qubit,entangle,channel,qalg,qec",
        "原子物理,atomicphysics|atom,fine,manyatom,selection",
        "分子光谱,molecularspectroscopy|molecule,spectra,raman",
        "固体物理,凝聚态物理,solidstatephysics,condensedmatter|lattice,reciprocal,phonon,bloch,tight,magnet",
        "半导体物理,semiconductorphysics|carriers,junction,transistor,exciton",
        "超导物理,superconductivity|meissner,london,gl,bcs",
        "量子场论,quantumfieldtheory|field,kg,dirac,canonical,prop,wick,renorm",
        "粒子物理,particlephysics|particle,threshold,quark,qed,qcd,ew",
        "原子核物理,核物理,nuclearphysics|nucleus,decay,shell,collective,nucleon",
        "狭义相对论,specialrelativity|light,sr,sr4,doppler",
        "广义相对论,引力论,generalrelativity,gravitation|equivalence,metric,geodesic,curvature,einstein,schwarz",
        "天体物理,astrophysics|distance,photometry,redshift,stellar,hr,galaxy",
        "宇宙学,cosmology|hubble,cosmo,thermalhistory,cmb,inflation",
        "数学物理方法,数学物理方程,mathematicalmethods|complex,vec,ode,fourier,pde,special,green",
        "计算物理,computationalphysics|simulation,iteration,pdesim,mc,nbody",
        "宇宙物理,天文学基础,天文学导论,introductiontoastronomy|sky,distance,photometry,kepler,stellar,galaxy",
        "非线性动力学,混沌导论,nonlineardynamics|phase,bifur,chaos,poincare,kam",
        "多体物理,多体理论,manybodyphysics,manybodytheory|secondq,meanq,tensor,hubbard",
        "相变与临界现象,criticalphenomena|ising,meanfield,landau,critical,rg",
        "生物物理,软物质,biophysics,softmatter|brown,polymer,colloid,membrane",
        "天体力学,celestialmechanics|central,three,kepler,orbitcheck",
        "广义相对论与宇宙学|metric,einstein,cosmo,cmb",
        "误差分析,测量不确定度,erroranalysis|prob,uncertainty,calibrate,fit,bootstrap",
        "物理实验,实验物理,experimentalphysics|observe,uncertainty,calibrate,design,fit,research"
    };
    static string Normalize(string value){return new string((value??"").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());}
    public static List<Topic> Suggest(Model model,string title){
        string text=Normalize(title);var ids=new List<string>();if(text.Length<2)return new List<Topic>();
        foreach(var group in model.Groups.Where(g=>g.Root!=null))
            if(text==Normalize(group.Name)||group.Aliases.Any(a=>text==Normalize(a)))return new List<Topic>{group.Root};
        foreach(var t in model.Topics){if(t.Scope!=null)continue;string key=Normalize(t.Name);if(key.Length>=2&&text.Contains(key))ids.Add(t.Id);}
        if(!model.Data.Custom){
            string prefix=model.Data.IsPhysics?"p_":model.Data.IsMath?"m_":"";
            foreach(var rule in model.Data.IsPhysics?PhysicsRules:model.Data.IsMath?MathematicsRules:Rules){var halves=rule.Split('|');
                if(halves[0].Split(',').Any(text.Contains))
                    ids.AddRange(halves[1].Split(',').Select(id=>prefix+id));}
        }
        if(ids.Count==0){
            var separators=new[]{"、","与","及","和","，"};
            foreach(var t in model.Topics){
                if(t.Scope==null&&t.Name.Split(separators,StringSplitOptions.RemoveEmptyEntries).Select(Normalize).Any(s=>s.Length>=3&&text.Contains(s)))ids.Add(t.Id);
            }
        }
        return ids.Distinct().Where(model.Index.ContainsKey).Take(10).Select(id=>model.Index[id]).ToList();
    }
    public static string Category(IEnumerable<Topic> topics){
        return topics.GroupBy(t=>t.Area).OrderByDescending(g=>g.Count()).Select(g=>g.Key).FirstOrDefault()??"未分类";
    }
}
}
