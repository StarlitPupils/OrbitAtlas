#include "OrbitDesk.h"
using namespace Atlas;
namespace {
constexpr float Left=312,Width=1128;
}
bool SOrbitDesk::OverChart()const{return Tab==4&&Graph&&Over(Left,195+ToolbarHeight,Width,669-ToolbarHeight);}
void SOrbitDesk::ChartZoom(float factor){
    if(!Graph)return;
    float next=FMath::Clamp(GraphScale*factor,.14f,3.f);
    GraphPan=Pointer+(GraphPan-Pointer)*(next/GraphScale);GraphScale=next;
}
void SOrbitDesk::ReadChart(){
    const float Top=195+ToolbarHeight,Height=864-Top;
    PlayingLinks=false;Edges.Reset();Nodes.Reset();
    if(!Graph)return;
    ChartType=Str(Graph,TEXT("type"));
    float w=FMath::Max(1.,Num(Graph,TEXT("width"))),h=FMath::Max(1.,Num(Graph,TEXT("height")));
    float fit=FMath::Min(Width/w,Height/h);
    GraphScale=FMath::Clamp(fit,ChartType==TEXT("map")?.72f:.88f,1.24f);
    GraphPan=P(Left+FMath::Max(0.f,(Width-w*GraphScale)*.5f),Top+FMath::Max(0.f,(Height-h*GraphScale)*.5f));
    for(int i=0;i<Count(Graph,TEXT("nodes"));i++){
        auto n=Item(Graph,TEXT("nodes"),i);
        Node node;
        node.Action=Num(n,TEXT("id"));node.Style=Num(n,TEXT("style"));node.Score=Num(n,TEXT("score"));
        node.Title=Str(n,TEXT("title"));node.Sub=Str(n,TEXT("sub"));
        node.Pos=P(Num(n,TEXT("x")),Num(n,TEXT("y")));node.Size=P(Num(n,TEXT("w")),Num(n,TEXT("h")));
        Nodes.Add(node);
    }
    for(int i=0;i<Count(Graph,TEXT("links"));i++){
        auto line=Item(Graph,TEXT("links"),i);
        auto& v=line->GetArrayField(TEXT("points"));
        auto at=[&](int j){return P(v[2*j]->AsNumber(),v[2*j+1]->AsNumber());};
        int type=Num(line,TEXT("style"));
        if(type>1)PlayingLinks=true;
        if(v.Num()>=8)Edges.Add({at(0),at(1),at(2),at(3),type});
        if(v.Num()==16){
            Edges.Add({at(3),at(3),at(4),at(4),type});
            Edges.Add({at(4),at(5),at(6),at(7),type});
        }
    }
}
void SOrbitDesk::DrawChart(Paint& p)const{
    const float Top=195+ToolbarHeight,Height=864-Top;
    const auto c=Tone();
    p.Panel(Left,Top,Width,Height,0x081525,0x23445f);
    auto point=[&](P v){return v*GraphScale+GraphPan;};
    p.Flush();p.Layer+=2;
    p.Out.PushClip(FSlateClippingZone(p.Geo.ToPaintGeometry(P(Width*p.S,Height*p.S),FSlateLayoutTransform(p.ToLocal({Left,Top})))));
    float stride=FMath::Clamp(34.f*GraphScale,18.f,42.f);
    for(float x=Left+FMath::Fmod(GraphPan.X-Left,stride);x<Left+Width;x+=stride)
        for(float y=Top+FMath::Fmod(GraphPan.Y-Top,stride);y<Top+Height;y+=stride)p.Rect(x,y,1.6,1.6,c,.18f);
    if(ChartType==TEXT("radar")&&Nodes.Num()>2){
        P center=point({550,270});
        float radius=183*GraphScale;
        auto at=[&](int j,float f){return center+Orbit(TWO_PI*j/Nodes.Num()-HALF_PI,radius*f,radius*f);};
        for(int j=0;j<Nodes.Num();j++){
            p.Line(center,at(j,1),Muted,.46f);
            for(int k=1;k<=4;k++)p.Line(at(j,k*.25f),at(j+1,k*.25f),Muted,.55f);
            P a=at(j,Nodes[j].Score/100),b=at(j+1,Nodes[(j+1)%Nodes.Num()].Score/100);
            int t=p.Base();p.Vertex(center,Ink(c,.11f));p.Vertex(a,Ink(c,.29f));p.Vertex(b,Ink(c,.29f));p.Tri(t,t+1,t+2);
            p.Line(a,b,c,.98f,2.1);p.Glow(a,3,c);
        }
        for(int k=1;k<=4;k++){
            P label=at(0,k*.25f);
            p.Text(label.X+5,label.Y,FString::FromInt(k*25),11,Muted);
        }
    }
    for(const auto& edge:Edges){
        P a=point(edge.A),b=point(edge.B),d=point(edge.C),e=point(edge.D);
        if(FMath::Max(FMath::Max(a.X,b.X),FMath::Max(d.X,e.X))<Left||
           FMath::Min(FMath::Min(a.X,b.X),FMath::Min(d.X,e.X))>Left+Width||
           FMath::Max(FMath::Max(a.Y,b.Y),FMath::Max(d.Y,e.Y))<Top||
           FMath::Min(FMath::Min(a.Y,b.Y),FMath::Min(d.Y,e.Y))>Top+Height)continue;
        bool lit=edge.Style>1;
        auto curve=[&](float f){float t=1-f;return a*(t*t*t)+b*(3*t*t*f)+d*(3*t*f*f)+e*(f*f*f);};
        auto prev=a;
        int steps=Panning?10:24;
        for(int j=1;j<=steps;j++){
            P next=curve(float(j)/steps);
            if(edge.Style||j%2)p.Line(prev,next,lit?Cyan:edge.Style?0x548899:Violet,lit?.96f:.75f,lit?2:1.4f);
            if(lit&&!Panning)p.Line(prev,next,Cyan,.11f,7);
            prev=next;
        }
        if(lit&&Play&&!Panning)p.Glow(curve(FMath::Fmod(Phase*1.9f,1.f)),3,Cyan);
    }
    for(const auto& node:Nodes){
        auto v=point(node.Pos),s=node.Size*GraphScale;float x=v.X,y=v.Y,w=s.X,h=s.Y;
        if(x+w<Left||x>Left+Width||y+h<Top||y>Top+Height)continue;
        bool hot=Over(x,y,w,h);
        uint32 hue=node.Style==1?Cyan:node.Style==2?Gold:node.Style==3?c:0x96bbd3;
        if(node.Style!=4)p.Panel(x,y,w,h,hot?0x164660:node.Style==1?0x0e3d4c:0x10263c,hot?c:node.Style?hue:0x305272,7);
        // At overview zoom sacrifice secondary lines before they collide.
        const float heightPx=h*p.PixelScale();
        if(GraphScale<.39f||heightPx<13.f||(w-8)*p.PixelScale()<22.f)continue;
        const bool twoLines=!node.Sub.IsEmpty()&&heightPx>=32.f*p.UiScale;
        float font=FMath::Min(23.f,16.f*GraphScale);
        p.Center(x+w/2,y+h*(twoLines?.28f:.5f)-font*.64f,node.Title,font,node.Style==4?Muted:White,true,w-8);
        if(twoLines)p.Center(x+w/2,y+h*.72f-font*.5f,node.Sub,font*.8f,hue,true,w-8);
        if(ChartType==TEXT("radar")&&Nodes.Num()<3)p.Meter(x+12,y+h-10,w-24,node.Score/100,c,4);
    }
    p.Flush();p.Out.PopClip();p.Layer+=2;
    p.Text(319,871,TEXT("拖动平移     /     滚轮缩放     /     点击节点查看详情"),13,Muted);
    p.Text(1433,871,FString::FromInt(FMath::RoundToInt(GraphScale*100))+TEXT(" %"),14,c,true,100,1);
}
