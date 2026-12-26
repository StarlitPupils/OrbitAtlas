#pragma once
#include "CoreMinimal.h"
#include "Framework/Application/SlateApplication.h"
#include "Rendering/DrawElements.h"
#include "Rendering/SlateRenderer.h"
#include "Fonts/FontMeasure.h"
#include "Styling/CoreStyle.h"

// Geometry is kept in one design coordinate system shared by paint and hit testing.
namespace Atlas {
using P=FVector2f;
inline FColor Ink(uint32 rgb,float opacity=1.f){
    return FColor((rgb>>16)&255,(rgb>>8)&255,rgb&255,FMath::Clamp(FMath::RoundToInt(opacity*255),0,255));
}
inline P Orbit(float a,float rx,float ry,float twist=0.f){
    const float x=rx*FMath::Cos(a),y=ry*FMath::Sin(a);
    return P(x*FMath::Cos(twist)-y*FMath::Sin(twist),x*FMath::Sin(twist)+y*FMath::Cos(twist));
}
constexpr uint32 White=0xf1f8ff, Soft=0xb8cee7, Muted=0x86a4c8, Cyan=0x4ce5fc, Violet=0xb599ff, Gold=0xf9c37b;
struct Layout {
    float S;
    P Shift;
    Layout(const FGeometry& G){
        auto Size=G.GetLocalSize();
        S=FMath::Max(.05f,FMath::Min(float(Size.X/1480),float(Size.Y/900)));
        Shift=P((Size.X-1480*S)*.5,(Size.Y-900*S)*.5);
    }
    P ToLocal(P v)const{return Shift+v*S;}
    P Design(P v)const{return (v-Shift)/S;}
};
struct VertexBuffer {
    TArray<FSlateVertex> Vertices;
    TArray<SlateIndex> Indices;
};
struct Paint : Layout {
    const FGeometry& Geo;
    FSlateWindowElementList& Out;
    int32 Layer;
    TArray<FSlateVertex>& V;
    TArray<SlateIndex>& I;
    const FSlateBrush* WhiteBrush;
    float UiScale=1;
    TSharedRef<FSlateFontMeasure> Measures;
    Paint(const FGeometry& g,FSlateWindowElementList& o,int32 l,VertexBuffer& buffer):
        Layout(g),Geo(g),Out(o),Layer(l),V(buffer.Vertices),I(buffer.Indices),WhiteBrush(FCoreStyle::Get().GetBrush("WhiteBrush")),
        Measures(FSlateApplication::Get().GetRenderer()->GetFontMeasureService()){
        V.Reset();I.Reset();
    }
    void Flush(){
        if(V.IsEmpty())return;
        const auto Handle=FSlateApplication::Get().GetRenderer()->GetResourceHandle(*WhiteBrush,P(1,1),1.f);
        FSlateDrawElement::MakeCustomVerts(Out,Layer,Handle,V,I,nullptr,0,0);
        V.Reset();I.Reset();
    }
    int Base(){if(V.Num()>60000)Flush();return V.Num();}
    void Vertex(P v,FColor c){
        V.Add(FSlateVertex::Make<ESlateVertexRounding::Disabled>(Geo.GetAccumulatedRenderTransform(),ToLocal(v),P(.5f,.5f),c));
    }
    void Tri(int a,int b,int c){I.Add(a);I.Add(b);I.Add(c);}
    void Quad(P a,P b,P c,P d,FColor x,FColor y){
        int t=Base();Vertex(a,x);Vertex(b,x);Vertex(c,y);Vertex(d,y);
        Tri(t,t+1,t+2);Tri(t,t+2,t+3);
    }
    void Rect(float x,float y,float w,float h,uint32 color,float alpha=1){
        auto c=Ink(color,alpha);Quad({x,y},{x+w,y},{x+w,y+h},{x,y+h},c,c);
    }
    void Round(float x,float y,float w,float h,float r,uint32 color,float alpha=1){
        r=FMath::Max(0.f,FMath::Min(r,FMath::Min(w,h)*.5f));
        int t=Base();auto c=Ink(color,alpha);
        Vertex({x+w*.5f,y+h*.5f},c);
        for(int k=0;k<4;k++){
            P center(x+(k==0||k==3?w-r:r),y+(k<2?h-r:r));
            for(int j=0;j<=6;j++)Vertex(center+Orbit((k+j/6.f)*HALF_PI,r,r),c);
        }
        for(int k=0;k<28;k++)Tri(t,t+k+1,t+(k+1)%28+1);
    }
    void Panel(float x,float y,float w,float h,uint32 bg=0x0b192c,uint32 border=0x213952,float r=14){
        Round(x,y,w,h,r,border,.88f);Round(x+1,y+1,w-2,h-2,r-1,bg,.985f);
    }
    void Line(P a,P b,uint32 color,float alpha=1,float width=1){
        const P d=b-a;const float len=d.Size();
        if(len<.001f)return;
        P n(-d.Y/len*.5f,d.X/len*.5f);
        auto c=Ink(color,alpha*FMath::Min(1.f,width*S));
        auto e=width>1.5f?n*(width-.75f/S):n*.12f;
        auto f=n*(FMath::Max(width,1.f/S)+.65f/S);
        auto blank=c;blank.A=0;
        // Share the two inner rails. Keep the same six triangles and antialiased falloff.
        const int t=Base();
        Vertex(a-f,blank);Vertex(b-f,blank);Vertex(a-e,c);Vertex(b-e,c);
        Vertex(a+e,c);Vertex(b+e,c);Vertex(a+f,blank);Vertex(b+f,blank);
        for(int k=t;k<t+6;k+=2){Tri(k,k+1,k+3);Tri(k,k+3,k+2);}
    }
    void Light(P at,float rx,float ry,uint32 color,float alpha,bool solid=false,int count=20){
        int t=Base();const auto c=Ink(color,alpha);auto edge=c;
        if(!solid)edge.A=0;
        Vertex(at,c);
        // Cache unit circles for the repeated particle/glow sizes.
        struct UnitCircles {
            P V[21][20];
            UnitCircles(){
                for(int n=3;n<=20;n++)for(int k=0;k<n;k++)V[n][k]=Orbit(TWO_PI*k/n,1,1);
            }
        };
        static const UnitCircles circles;
        if(count>=3&&count<=20){
            for(int k=0;k<count;k++)Vertex(at+circles.V[count][k]*P(rx,ry),edge);
        }else for(int k=0;k<count;k++)Vertex(at+Orbit(TWO_PI*k/count,rx,ry),edge);
        for(int k=0;k<count;k++)Tri(t,t+k+1,t+(k+1)%count+1);
    }
    void Glow(P v,float radius,uint32 color,float alpha=1.f){
        Light(v,radius*5,radius*5,color,.12f*alpha,false,10);
        Light(v,radius*2,radius*2,color,.55f*alpha,false,8);
        Light(v,radius*.72f,radius*.72f,0xe1ffff,alpha,true,8);
    }
    void Ring(P v,float rx,float ry,float tilt,uint32 col,float alpha=1,float w=1,float start=0,float arc=TWO_PI){
        int n=FMath::Clamp(int32(FMath::Max(rx,ry)*arc/6),16,200);
        P prev=v+Orbit(start,rx,ry,tilt);
        for(int i=1;i<=n;i++){
            P p=v+Orbit(start+arc*i/n,rx,ry,tilt);
            Line(prev,p,col,alpha,w);prev=p;
        }
    }
    FSlateFontInfo Font(float size,bool bold){
        return FCoreStyle::GetDefaultFontStyle(bold?"Bold":"Regular",FMath::Max(7,FMath::RoundToInt(size*S*.75f)));
    }
    void Text(float x,float y,FString text,float size=16,uint32 color=White,bool bold=false,float limit=0,float align=0){
        if(text.IsEmpty())return;
        // The design canvas always fits. Scale type within its hit box rather than cropping controls.
        float factor=UiScale;
        if(factor>1&&limit>0){
            const float width=Measures->Measure(text,Font(size,bold)).X;
            factor=FMath::Clamp(limit*S/FMath::Max(width,1.f),1.f,UiScale);
        }
        y-=size*(factor-1.f)*.48f;
        auto font=Font(size*factor,bold);
        // Integer font sizes can round a fitted label just over its bounds.
        // Prefer the last size that fits before shortening the actual text.
        if(limit>0&&factor>1.f){
            const int base=Font(size,bold).Size;
            while(font.Size>base&&Measures->Measure(text,font).X>limit*S)--font.Size;
        }
        if(limit>0&&Measures->Measure(text,font).X>limit*S){
            int a=0,b=text.Len();
            while(b-a>1){
                int mid=(a+b)/2;
                if(Measures->Measure(text.Left(mid)+TEXT("…"),font).X>limit*S)b=mid;
                else a=mid;
            }
            text=text.Left(a)+TEXT("…");
        }
        if(align>0)x-=Measures->Measure(text,font).X*align/S;
        auto pos=ToLocal(P(x,y));
        FSlateDrawElement::MakeText(Out,Layer+1,Geo.ToPaintGeometry(P(1480*S,90*S),FSlateLayoutTransform(pos)),
            text,font,ESlateDrawEffect::None,FLinearColor::FromSRGBColor(Ink(color)));
    }
    void Center(float x,float y,const FString& s,float size=16,uint32 c=White,bool bold=false,float width=0){
        Text(x,y,s,size,c,bold,width,.5f);
    }
    void Meter(float x,float y,float w,float progress,uint32 color=Cyan,float h=5){
        Round(x,y,w,h,h*.5f,0x233956);
        if(progress>0)Round(x,y,FMath::Max(h,w*FMath::Clamp(progress,0.f,1.f)),h,h*.5f,color);
    }
};
}
