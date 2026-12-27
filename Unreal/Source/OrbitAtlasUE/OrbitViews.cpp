#include "OrbitDesk.h"
#include "Engine/Engine.h"
#include "Engine/GameViewportClient.h"
#include "Widgets/SWindow.h"
using namespace Atlas;
namespace {
FString NumText(double n){return FString::FromInt(int(n));}
FString Decimal(double n){return FString::Printf(TEXT("%.1f"),n);}
FString Percent(double n){return Decimal(n)+TEXT("%");}
float Ratio(double a,double b){return b>0?float(a/b):0.f;}
}

void SOrbitDesk::Reader(Paint& p)const{
    auto m=Profile();uint32 c=Tone();int n=Count(m,TEXT("books"));
    if(!n){
        p.Panel(310,222,1134,637);
        Field.Draw(p,{875,443},Subject%3,Phase,Yaw,Pitch,.74f,c);
        p.Center(875,644,TEXT("还没有在读记录"),23,White,true);
        p.Center(875,691,TEXT("添加一本书，记录两次递增页码后即可估算读完时间。"),16,Soft);
        Button(p,701,763,165,48,TEXT("教材库"),105);
        Button(p,883,763,166,48,TEXT("添加记录"),109,true);
        return;
    }
    for(int i=0;i<6;i++){
        int index=Page*6+i;
        auto book=Item(m,TEXT("books"),index);if(!book)break;
        float y=211+i*97;bool hot=Zone(307,y,664,87,400+i);
        p.Panel(307,y,664,87,index==Selected?0x102b45:0x0b192c,index==Selected||hot?c:0x223953);
        p.Text(327,y+12,Str(book,TEXT("name")),18,White,true,438);
        FString duration=Str(book,TEXT("duration"));
        if(p.PixelScale()<.95f)duration.RemoveFromStart(TEXT("预计还需 "));
        p.Text(948,y+14,duration,15,c,true,175,1);
        float f=Ratio(Num(book,TEXT("page")),Num(book,TEXT("total")));
        p.Meter(328,y+52,432,f,c,6);p.Text(944,y+42,Str(book,TEXT("progress")),18,White,true,0,1);
    }
    if(Page>0)Button(p,308,807,110,44,TEXT("上一页"),10);
    if((Page+1)*6<n)Button(p,430,807,110,44,TEXT("下一页"),11);
    Button(p,803,807,166,44,TEXT("添加记录"),109);
    auto book=Item(m,TEXT("books"),Selected);if(!book)return;
    p.Panel(994,211,450,645);
    p.Text(1024,247,TEXT("阅读详情"),16,c,true);
    p.Text(1024,291,Str(book,TEXT("name")),23,White,true,377);
    p.Text(1024,333,NumText(Num(book,TEXT("page")))+TEXT(" / ")+NumText(Num(book,TEXT("total")))+TEXT(" ")+Str(book,TEXT("unit")),19,Soft,true);
    p.Text(1024,391,Str(book,TEXT("duration")),26,c,true,386);
    p.Text(1024,435,Str(book,TEXT("timing")),16,Soft,false,382);
    FString basis=Str(book,TEXT("basis"));
    int32 split;
    const bool wrap=basis.FindLastChar(TCHAR(0x00B7),split);
    if(wrap){
        p.Text(1024,471,basis.Left(split).TrimEnd(),14,Muted,false,389);
        p.Text(1024,660,basis.Mid(split+1).TrimStart(),14,Soft,false,389);
    }else p.Text(1024,471,basis,14,Muted,false,389);
    if(Input->GetVisibility()==EVisibility::Visible){
        p.Text(1024,511,TEXT("当前页码"),16,White,true);
        Button(p,1265,545,148,48,TEXT("保存页码"),6,true);
    }
    p.Text(1024,623,TEXT("最近更新   ")+Str(book,TEXT("stamp")),15,Muted,false,383);
    p.Text(1024,701,TEXT("估算含两次记录间的休息时间。"),15,Soft,false,390);
    Button(p,1024,762,185,48,TEXT("知识点与进度"),111);
    Button(p,1220,762,194,48,TEXT("更新历史"),112);
}
void SOrbitDesk::Detail(Paint& p,const Obj& f,float x,float y,float w,float h)const{
    p.Panel(x,y,w,h,0x0b1c32,0x275477);
    if(!f){p.Text(x+24,y+48,TEXT("试试本学科的知识点或教材名"),17,Muted);return;}
    uint32 c=Tone();float left=x+27,limit=w-54;
    p.Text(left,y+23,Str(f,TEXT("area"))+TEXT("   /   L")+NumText(Num(f,TEXT("level"))),15,c,true,limit);
    p.Text(left,y+58,Str(f,TEXT("name")),25,White,true,limit);
    p.Text(left,y+108,Str(f,TEXT("advice")),17,Soft,true,limit);
    auto needs=Str(f,TEXT("needs"));
    p.Text(left,y+147,TEXT("前置知识   ")+(needs.IsEmpty()?FString(TEXT("无必修前置")):needs),15,Muted,false,limit);
    p.Rect(left,y+190,limit,1,0x224362);
    p.Text(left,y+211,TEXT("学习任务"),15,c,true);
    FString task=Str(f,TEXT("task"));
    const float glyph=FMath::Max(16.f*p.PixelScale(),14.f)*p.UiScale;
    int wrap=FMath::Max(10,int(limit*p.PixelScale()/(glyph+1.f)));
    for(int i=0;i<3&&i*wrap<task.Len();i++)p.Text(left,y+241+29*i,task.Mid(i*wrap,wrap),16,White,false,limit);
    p.Text(left,y+332,TEXT("推荐教材"),15,c,true);
    p.Text(left,y+362,Str(f,TEXT("book")),17,White,true,limit);
    p.Text(left,y+395,Str(f,TEXT("source")),14,Soft,false,limit);
    bool missing=Str(f,TEXT("first"))!=Str(f,TEXT("id"));
    Button(p,left,y+h-70,143,44,TEXT("知识点详情"),3);
    if(missing)Button(p,left+155,y+h-70,140,44,TEXT("查看先修"),5);
    if(!f->GetBoolField(TEXT("done")))Button(p,x+w-174,y+h-70,146,44,TEXT("加入计划"),4,true);
}
FString SOrbitDesk::Rating(const Obj& item)const{
    return Percent(Num(item,Normalized?TEXT("share"):TEXT("fit")));
}
void SOrbitDesk::Advisor(Paint& p)const{
    uint32 c=Tone();
    p.Panel(309,204,1135,78,0x0b192a,0x214661);
    Button(p,1264,219,162,48,TEXT("分析目标"),6,true);
    Button(p,310,301,159,38,TEXT("下一步学什么"),7);
    Button(p,480,301,151,38,TEXT("复习薄弱项"),8);
    Button(p,1058,301,165,38,TEXT("独立推荐度"),27,!Normalized);
    Button(p,1234,301,190,38,TEXT("归一化百分比"),28,Normalized);
    Button(p,648,301,151,38,TEXT("下一步推荐"),113);
    auto source=Answer?Answer:Profile();const TCHAR* key=Answer?TEXT("items"):TEXT("picks");
    int n=Count(source,key);
    if(n==0)p.Text(322,406,Question==TEXT("复习薄弱项")?TEXT("有阅读或自测记录后可分析薄弱项。"):TEXT("没有匹配结果，请调整问题或切换学科。"),17,Soft);
    for(int i=0;i<FMath::Min(n,6);i++){
        auto f=Item(source,key,i);float y=362+84*i;
        bool hot=Zone(310,y,494,75,500+i);
        p.Panel(310,y,494,75,i==Pick?0x11314b:0x0b192c,hot||i==Pick?c:0x223e58);
        p.Text(329,y+11,Str(f,TEXT("name")),18,White,true,320);
        p.Text(329,y+40,Str(f,TEXT("branch")),14,Muted,false,320);
        p.Text(779,y+21,f->GetBoolField(TEXT("done"))?FString(TEXT("已学习")):Rating(f),20,c,true,108,1);
    }
    Detail(p,Focus(),827,362,618,496);
    p.Text(315,868,Normalized?TEXT("归一化占比按本组待学候选计算，合计 100%。"):TEXT("每项独立评分，100% 表示最推荐。基于本地目录与个人进度。"),13,Muted);
}
void SOrbitDesk::Assessment(Paint& p)const{
    auto m=Profile();uint32 c=Tone();
    p.Panel(309,212,661,641);
    p.Text(338,241,TEXT("多维能力图"),21,White,true);
    p.Text(934,244,TEXT("知识掌握   /   100"),15,Muted,false,0,1);
    const P center(641,519);
    int n=Count(m,TEXT("areas"));
    if(!n){p.Center(630,500,TEXT("请先在工作台添加知识点"));return;}
    auto v=[&](int i,float r){return center+Orbit(i*TWO_PI/n-HALF_PI,r,r);};
    TArray<P> edges;
    for(int i=0;i<n;i++){
        auto axis=Item(m,TEXT("areas"),i);
        for(int j=1;j<=5;j++)p.Line(v(i,j*39),v(i+1,j*39),c,.22f);
        p.Line(center,v(i,195),c,.26f);edges.Add(v(i,Num(axis,TEXT("score"))*1.95f));
        P label=v(i,233);bool hot=Zone(label.X-86,label.Y-24,172,51,300+i);
        p.Center(label.X,label.Y-23,Str(axis,TEXT("name")),15,hot||Axis==i?c:White,true,172);
        p.Center(label.X,label.Y+6,Str(axis,TEXT("points")),15,c,true);
    }
    for(int i=0;i<n;i++){
        int idx=p.Base();p.Vertex(center,Ink(c,.03f));p.Vertex(edges[i],Ink(c,.32f));p.Vertex(edges[(i+1)%n],Ink(c,.32f));
        p.Tri(idx,idx+1,idx+2);p.Line(edges[i],edges[(i+1)%n],c,1,2);p.Glow(edges[i],2.3f,c);
    }
    p.Center(638,805,TEXT("点击图中维度或右侧列表，打开下一级能力图"),15,Muted);
    p.Panel(996,212,448,641);
    auto a=Item(m,TEXT("areas"),Axis);
    p.Text(1028,248,a?Str(a,TEXT("name")):TEXT("综合能力"),21,White,true,360);
    p.Text(1026,291,Str(a?a:m,TEXT("points"))+TEXT(" / 100"),43,c,true);
    const auto scope=a?a:m;
    const FString basis=a?TEXT("知识点加权"):TEXT("阅读 ")+Str(m,TEXT("readingPoints"))+TEXT("  +  知识 ")+Str(m,TEXT("knowledgePoints"));
    p.Text(1028,352,FString::Printf(TEXT("已学 %d / %d 项    ·    %s"),int(Num(scope,TEXT("done"))),
        int(Num(scope,TEXT("total"))),*basis),15,Muted,false,378);
    for(int i=0;i<n;i++){
        float y=390+i*44;
        bool hot=Zone(1026,y-5,383,39,300+i);
        auto t=Item(m,TEXT("areas"),i);
        p.Text(1029,y,Str(t,TEXT("name")),15,i==Axis||hot?c:Soft,false,168);
        p.Meter(1214,y+10,128,Num(t,TEXT("score"))*.01f,c);
        p.Text(1408,y,Str(t,TEXT("points")),15,White,true,85,1);
    }
    Button(p,1027,770,385,52,TEXT("维度明细与能力自测"),15,true);
}
int32 SOrbitDesk::OnPaint(const FPaintArgs& args,const FGeometry& g,const FSlateRect& clip,
    FSlateWindowElementList& list,int32 layer,const FWidgetStyle& style,bool enabled)const{
    Hits.Reset();Paint p(g,list,layer,Mesh);
    p.UiScale=FMath::Min(UiScale,FMath::Clamp(p.PixelScale()+.51f,1.08f,1.32f));
    if(Tab==5){
        p.Rect(-2000,-1500,6000,4000,0x040918);
        const auto c=Tone();
        p.Light({740,450},725,555,c,.085f,false,64);
        for(int k=0;k<3;++k)p.Ring({740,450},438+k*20,379+k*16,.06f*Phase,c,.19f);
        Field.Draw(p,{740,450},Subject%3,Phase,Yaw,Pitch,Zoom*1.78f,c);
        p.Flush();p.Layer+=2;
        Button(p,37,38,140,50,TEXT("←  返回星图"),200);
        p.Center(740,37,Str(Profile(),TEXT("name")),23,White,true);
        p.Center(740,853,TEXT("拖动旋转    /    滚轮缩放    /    空格暂停    /    Esc 返回"),16,Soft);
    }else Frame(p);
    p.Flush();p.Layer+=2;
    if(Profile()){
        if(Tab==0)Galaxy(p);else if(Tab==1)Reader(p);else if(Tab==2)Advisor(p);else if(Tab==3)Assessment(p);else if(Graph)DrawChart(p);
    }
    p.Flush();p.Layer+=2;
    int top=SCompoundWidget::OnPaint(args,g,clip,list,layer+7,style,enabled);
    p.Layer=top+2;
    if(Pending&&Waiting>.18f){
        p.Round(312,86,1132,2,1,0x132941);
        p.Round(312+FMath::Fmod(Waiting*530.f,960.f),86,171,2,1,Tone());
    }
    if(NoticeTTL>0){
        p.Panel(493,794,570,60,0x15354c,0x3fa6bc);
        p.Center(778,810,Notice,17,White,true,535);
    }
    p.Flush();
    return p.Layer+1;
}

bool SOrbitDesk::Over(float x,float y,float w,float h)const{
    return Pointer.X>=x&&Pointer.X<x+w&&Pointer.Y>=y&&Pointer.Y<y+h;
}
bool SOrbitDesk::Zone(float x,float y,float w,float h,int code)const{
    Hits.Add({x,y,w,h,code});return Over(x,y,w,h);
}
uint32 SOrbitDesk::Tone()const{return Subject==0?Cyan:Subject==1?Violet:Subject==2?Gold:0x6decbb;}
void SOrbitDesk::Button(Paint& p,float x,float y,float w,float h,const FString& label,int code,bool solid)const{
    bool hot=Zone(x,y,w,h,code);uint32 c=Tone();
    if(solid){
        if(hot)p.Light({x+w*.5f,y+h*.5f},w*.9f,h*1.8f,c,.24f);
        p.Round(x,y,w,h,9,hot?White:c);
    }else p.Panel(x,y,w,h,hot?0x173951:0x102438,hot?c:0x2b475e,9);
    p.Center(x+w/2,y+h*.5f-11,label,16,solid?0x031729:hot?White:c,true,w-12);
}
void SOrbitDesk::Glyph(Paint& p,int glyph,P pos,uint32 c)const{
    auto edge=[&](int x,int y,int u,int v){p.Line(pos+P(x,y),pos+P(u,v),c,1,1.8f);};
    auto dot=[&](int x,int y){p.Light(pos+P(x,y),2.7f,2.7f,c,1,true,12);};
    switch(glyph){
    case 0:case 6:
        p.Ring(pos,12,5,-.6f,c,1,1.7f);p.Ring(pos,12,5,.6f,c,1,1.7f);dot(0,0);break;
    case 1:case 9:
        for(int x:{-10,0}){edge(x,-8,x,8);edge(x,-8,x+10,-6);edge(x,8,x+10,10);}edge(10,-6,10,10);break;
    case 2:case 7:
        edge(0,-11,3,-3);edge(3,-3,10,0);edge(10,0,3,3);edge(3,3,0,11);
        edge(0,11,-3,3);edge(-3,3,-10,0);edge(-10,0,-3,-3);edge(-3,-3,0,-11);dot(9,-9);break;
    case 3:
        for(int j=0;j<6;j++)p.Line(pos+Orbit(j*PI/3,11,11),pos+Orbit((j+1)*PI/3,11,11),c,1,2);
        dot(0,0);break;
    case 4:p.Ring(pos,10,10,0,c,1,1.8f);edge(0,-5,0,0);edge(0,0,5,3);break;
    case 5:p.Ring(pos,10,10,0,c,1,1.8f);edge(-5,0,-1,4);edge(-1,4,5,-4);break;
    case 8:edge(-8,7,-8,-7);edge(-8,-7,8,0);edge(-8,7,8,0);dot(-8,7);dot(-8,-7);dot(8,0);break;
    default:p.Ring(pos,9,9,0,c,1,1.6f);dot(0,0);break;
    }
}
void SOrbitDesk::Frame(Paint& p)const{
    auto m=Profile();uint32 c=Tone();
    p.Rect(-2000,-1500,6000,4000,0x030912);
    p.Light({800,410},780,710,0x114080,.28f,false,48);
    p.Light({800,365},440,440,c,.04f,false,48);
    FRandomStream rng(1443);
    for(int i=0;i<(Tab==0?740:124);i++){
        P v(rng.FRandRange(260,1480),rng.FRandRange(85,900));
        float t=.65f+.35f*sinf(i+Phase*.9f);
        p.Light(v,1.35f,1.35f,i%5==0?c:0xbdd7ff,t*.67f,false,4);
        if(i%62==0)p.Glow(v,1.7f,0x70beff,t);
    }
    p.Rect(-2000,-1200,5300,1282,0x07111f,.96f);p.Rect(-2000,82,5300,1,0x213651);
    p.Rect(-2000,83,2268,2000,0x081322,.97f);p.Rect(267,83,1,1800,0x1c3046);
    P emblem(53,41);p.Light(emblem,39,39,c,.14f);
    for(int i=0;i<3;i++)p.Ring(emblem,24,9,i*PI/3+Phase*.11f,c,.96f,1.75f);
    p.Glow(emblem,5,c);p.Glow(emblem+Orbit(Phase,24,9,Phase*.11f),2.6f,c);
    const float requested=p.UiScale;
    p.UiScale=1.f;
    p.Text(83,24,TEXT("OrbitAtlas"),23,White,true,134);
    p.Text(220,34,TEXT("1.4.5"),12,c,true,51);
    p.UiScale=requested;
    int n=Count(Data,TEXT("subjects"));
    float x=306;
    for(int i=0;i<FMath::Min(3,n);i++){
        auto s=Item(Data,TEXT("subjects"),i);float w=i==0?264:145;
        bool over=Zone(x,9,w,70,1000+i);
        if(i==Subject||over)p.Round(x,16,w,50,11,0x122b44,i==Subject?1:.57f);
        if(i==Subject)p.Round(x+20,79,w-40,3,1,c);
        p.Center(x+w/2,28,Str(s,TEXT("name")),18,i==Subject?c:over?White:Soft,true,w-16);
        x+=w+7;
    }
    if(n>3)Button(p,x,22,149,39,Subject>=3?Str(m,TEXT("name")):TEXT("更多学科"),14);
    Button(p,1049,22,156,39,IsBorderless()?TEXT("窗口化   F11"):TEXT("全屏   F11"),21);
    Button(p,1228,22,105,39,Play?TEXT("暂停动效"):TEXT("开启动效"),1);
    Button(p,1344,22,100,39,TEXT("设置"),107);
    auto nav=[&](int index,int y,int code,const TCHAR* title,bool selected){
        bool over=Zone(19,y,227,49,code);
        if(over||selected)p.Panel(19,y,227,49,selected?0x11334a:0x102237,selected?0x245578:0x1d3b54,9);
        if(selected)p.Round(19,y+10,3,29,1,c);
        Glyph(p,index,{47.f,y+25.f},selected||over?c:Muted);
        p.Text(75,y+12,title,18,selected?c:over?White:Soft,selected,162);
        if(code==100||code==101||code==106)
            p.Text(224,y+15,NumText(Num(m,code==100?TEXT("planned"):code==101?TEXT("finished"):TEXT("reading"))),15,selected?c:Muted,true,46,1);

    };
    // Keep the familiar workspace / subject order across all three disciplines.
    const int section=Tab==4?int(Num(Sheet,TEXT("nav"))):-1;
    const TCHAR* tabs[]={TEXT("学科星图"),TEXT("阅读进度"),TEXT("AI 导学"),TEXT("能力评估")};
    p.Text(34,104,TEXT("工作空间"),14,Muted,true);
    nav(0,133,110,TEXT("模板库"),section==110);
    nav(8,184,104,TEXT("跨学科同步"),section==104);
    p.Rect(34,249,201,1,0x233d52);
    p.Text(34,266,TEXT("学科模块"),14,Muted,true);
    nav(5,295,101,TEXT("已学习"),section==101);
    nav(4,346,100,TEXT("未学习"),section==100);
    nav(1,397,106,TEXT("正在学习"),section==106);
    nav(7,448,103,TEXT("路线图"),section==103);
    nav(3,499,203,TEXT("能力评估"),Tab==3||section==108);
    nav(6,550,102,TEXT("知识点"),section==102);
    p.Rect(34,613,201,1,0x233d52);
    p.Text(34,628,TEXT("学习工具"),14,Muted,true);
    nav(0,656,200,tabs[0],Tab==0);
    nav(1,706,201,tabs[1],Tab==1);
    nav(2,756,202,tabs[2],Tab==2);
    nav(1,806,105,TEXT("教材库"),section==105);
    p.Center(132,866,TEXT("本地档案    ·    v1.4.5"),13,Muted,true);
    if(!m){p.Center(860,403,TEXT("请从 OrbitAtlas.exe 启动以载入本地档案"),24);return;}
    if(Tab==4&&Sheet){
        Button(p,310,117,105,46,TEXT("←  返回"),16);
        p.Text(436,106,Str(Sheet,TEXT("title")),29,White,true,560);
        const bool display=Num(Sheet,TEXT("nav"))==107&&Str(Sheet,TEXT("title"))==TEXT("显示与设置");
        p.Text(437,148,Str(Sheet,TEXT("caption")),15,Muted,false,Graph?562:display?292:970);
        if(Graph){
            Button(p,1023,117,91,42,TEXT("适应"),20);Button(p,1124,117,68,42,TEXT("－"),19);Button(p,1201,117,68,42,TEXT("＋"),18);
            Button(p,1278,117,163,42,TEXT("还原视图"),17);
        }else if(display){
            const auto size=GEngine->GameViewport->GetWindow();
            if(size){
                const auto bounds=size->GetClientSizeInScreen();
                p.Text(1241,125,FString::Printf(TEXT("%d × %d"),int(bounds.X),int(bounds.Y)),16,c,true,239,1);
            }
            Button(p,1256,117,181,42,TEXT("恢复窗口大小"),22);
            Button(p,744,117,56,39,TEXT("－"),24);
            Button(p,808,117,112,39,FString::FromInt(FMath::RoundToInt(UiScale*100))+TEXT(" %"),26);
            Button(p,928,117,56,39,TEXT("＋"),25);
        }else p.Text(1430,113,Str(m,TEXT("name")),16,c,true,411,1);
        return;
    }
    if(Tab==0)Button(p,939,129,125,42,TEXT("放大观察"),205);
    p.Text(313,114,Tab==0?TEXT("SUBJECT  /  01"):Tab==1?TEXT("READING  /  02"):Tab==2?TEXT("INTELLIGENCE  /  03"):TEXT("ASSESSMENT  /  04"),14,c,true);
    p.Text(310,141,Tab==0?Str(m,TEXT("name")):FString(tabs[Tab]),34,White,true,Tab==0?608:725);
    if(Tab!=0)p.Text(1428,152,Str(m,TEXT("name")),17,Soft,false,400,1);
}
void SOrbitDesk::Galaxy(Paint& p)const{
    auto m=Profile();uint32 c=Tone();const P center(678,486);
    int count=Count(m,TEXT("areas"));
    p.Light(center,346,346,0x0075ce,.095f,false,60);
    for(int j=0;j<3;j++)p.Ring(center,266+8*j,266+8*j,0,c,j==0?.22f:.08f,1);
    for(int k=0;k<144;k++){
        float u=k*PI/72+Phase*.03f;
        p.Line(center+Orbit(u,258,258),center+Orbit(u,k%6?262:268,k%6?262:268),c,k%6?.17f:.57f);
    }
    for(int j=0;j<4;j++){
        float u=j*HALF_PI+Phase*.08f;
        p.Ring(center,282,282,0,c,.71f,2,u,.23f);p.Glow(center+Orbit(u,282,282),2.5f,c);
    }
    Field.Draw(p,center,Subject%3,Phase,Yaw,Pitch,Zoom,c);
    for(int j=0;j<count;j++){
        const auto area=Item(m,TEXT("areas"),j);
        float u=TWO_PI*j/FMath::Max(1,count)-HALF_PI;
        P v=center+Orbit(u,266,266);
        P a=center+Orbit(u,296,252);
        bool hot=Zone(a.X-78,a.Y-27,156,54,300+j);
        if(Axis==j||hot){p.Light(v,74,74,c,.23f);p.Ring(center,266,266,0,c,1,3,u-.22f,.44f);}
        bool all=Num(area,TEXT("done"))>0&&Num(area,TEXT("done"))==Num(area,TEXT("total"));
        p.Panel(a.X-78,a.Y-27,156,54,hot||Axis==j?0x12405a:0x0b1c30,hot||Axis==j?c:0x29506c,12);
        p.Center(a.X,a.Y-21,Str(area,TEXT("name")),16,Axis==j?c:White,true,147);
        p.Center(a.X,a.Y+5,NumText(Num(area,TEXT("done")))+TEXT(" / ")+NumText(Num(area,TEXT("total"))),13,all?0x4ce8bf:Muted,true);
        p.Glow(a-Orbit(u,78,27),Axis==j?4:2.2f,c);
    }
    p.Text(313,784,TEXT("拖动旋转   /   滚轮缩放   /   选择维度查看推荐"),14,Muted,false,596);
    Button(p,920,774,115,38,TEXT("复位星图"),2);
    p.Panel(308,824,738,54,0x0a1b31,0x1a3852);
    p.Text(330,840,TEXT("已学知识点"),15,Soft);
    double complete=Num(m,TEXT("done")),total=Num(m,TEXT("total"));
    p.Text(455,838,NumText(complete)+TEXT(" / ")+NumText(total),18,c,true);
    p.Meter(580,848,300,Ratio(complete,total),c,6);
    p.Text(1014,837,Percent(Ratio(complete,total)*100),20,c,true,120,1);
    p.Panel(1080,116,366,213);
    p.Text(1104,139,TEXT("学习概览"),19,White,true);p.Text(1418,141,TEXT("本学科"),14,Muted,false,0,1);
    const TCHAR* labels[]={TEXT("在读记录"),TEXT("在学知识点"),TEXT("能力分")};
    for(int i=0;i<3;i++){
        p.Text(1105,183+42*i,labels[i],16,Soft);
        p.Text(1416,178+42*i,i==0?NumText(Count(m,TEXT("books"))):i==1?NumText(Num(m,TEXT("active"))):Str(m,TEXT("points"))+TEXT(" / 100"),21,i==2?c:White,true,159,1);
    }
    p.Panel(1080,349,366,529,0x0a182c,0x21506d);
    Glyph(p,2,{1115,388},c);p.Text(1139,374,TEXT("AI 导学"),20,White,true);
    Button(p,1332,371,94,34,TEXT("换一个"),13);
    auto f=Focus();
    if(f){
        p.Text(1106,434,Axis>=0?Str(Item(m,TEXT("areas"),Axis),TEXT("name")):TEXT("建议下一步"),15,Muted,true,300);
        p.Text(1105,465,Str(f,TEXT("name")),24,White,true,309);
        p.Text(1106,514,Normalized?TEXT("归一化占比"):TEXT("独立推荐度"),15,Soft);
        p.Text(1417,502,Rating(f),28,c,true,145,1);
        p.Meter(1106,551,313,Num(f,Normalized?TEXT("share"):TEXT("fit"))*.01f,c,5);
        const auto advice=Str(f,TEXT("advice"));
        int adviceChars=FMath::Max(8,FMath::FloorToInt(308*p.PixelScale()/(FMath::Max(15.f*p.PixelScale(),14.f)*p.UiScale+.6f)));
        p.Text(1106,571,advice.Left(adviceChars),15,Soft,false,310);
        if(advice.Len()>adviceChars)p.Text(1106,601,advice.Mid(adviceChars),15,Soft,false,310);
        p.Text(1106,640,TEXT("推荐教材"),14,Muted,true);
        p.Text(1106,667,Str(f,TEXT("book")),16,White,true,309);
        p.Text(1106,693,Str(f,TEXT("source")),14,Muted,false,309);
        Button(p,1106,749,148,48,TEXT("查看详情"),3);
        Button(p,1268,749,151,48,TEXT("加入计划"),4,true);
    }else p.Text(1106,483,TEXT("暂无待学知识点"),17,Soft);
    Button(p,1106,811,148,43,TEXT("向 AI 提问"),12);
    Button(p,1268,811,151,43,TEXT("下一步推荐"),113);
}
