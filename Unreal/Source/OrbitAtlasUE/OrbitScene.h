#pragma once
#include "OrbitPaint.h"

namespace Atlas {
// Parametric surfaces in world space. The same camera projects particle
// positions, connective tissue and lighting as the learner rotates the view.
struct Scene {
    struct Particle { FVector3f Pos; float Size; int Type; };
    TArray<Particle> Points;
    TArray<FIntPoint> Segments;
    TArray<P> projected;
    TArray<float> depth;
    int Kind=-1;
    static FVector3f Shape(int mode,float u,float v){
        using V3=FVector3f;
        if(mode==0){
            // Two folded hemispheres with a narrow longitudinal fissure.
            float x=cosf(u)*sinf(v),y=sinf(u)*sinf(v),z=cosf(v);
            float ridge=1+.055f*sinf(16*y+4*sinf(10*x)+3*z)*cosf(10*z+2*sinf(6*y))+.024f*sinf(26*x+5*z);
            float groove=.15f*expf(-x*x*85.f);
            return V3((x*.93f+(x<0?-.037f:.037f))*ridge,y*ridge,(z*.83f*(1-groove)+.05f*cosf(y*3))*ridge);
        }
        if(mode==1){
            // A trefoil tube, transported in the normal plane of the curve.
            auto knot=[](float t){return V3(sinf(t)+2*sinf(2*t),cosf(t)-2*cosf(2*t),-sinf(3*t));};
            V3 a=knot(u),t=(knot(u+.002f)-knot(u-.002f)).GetSafeNormal();
            V3 n=V3::CrossProduct(t,V3::UnitZ()).GetSafeNormal(),b=V3::CrossProduct(n,t);
            return (a+.53f*(n*cosf(v)+b*sinf(v)))*.33f;
        }
        return V3(sinf(v)*cosf(u),sinf(v)*sinf(u),cosf(v))*(.41f+.04f*sinf(8*u+3*v));
    }
    void Build(int mode){
        if(Kind==mode)return;
        Kind=mode;Points.Reset();Segments.Reset();
        FRandomStream rng(9217+mode);
        int nx=mode==1?148:86,ny=mode==1?24:36;
        for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){
            float u=TWO_PI*i/nx,v=(mode==1?TWO_PI:PI)*(j+.5f)/ny;
            int k=Points.Add({Shape(mode,u,v),float(rng.FRandRange(.6f,1.9f)),rng.FRand()<.033f?2:0});
            if(i%2==0||j%2==0)Segments.Emplace(k,j*nx+(i+1)%nx);
            if(j&&i%2==0)Segments.Emplace(k,k-nx);
            if(j&&rng.FRand()<.27)Segments.Emplace(k,k-nx+(i==nx-1?1-nx:1));
        }
        for(int i=0;i<1300;i++){
            FVector3f pos=Shape(mode,rng.FRand()*TWO_PI,rng.FRand()*(mode==1?TWO_PI:PI));
            Points.Add({pos*float(rng.FRandRange(.89f,1.15f)),float(rng.FRandRange(.6f,1.3f)),1});
        }
    }
    void Draw(Paint& p,P center,int mode,float phase,float yaw,float pitch,float zoom,uint32 tint){
        Build(mode);
        float r=170*zoom;
        const float a=phase*.115f+yaw,b=.25f+sinf(phase*.19f)*.13f+pitch;
        const float sa=sinf(a),ca=cosf(a),sb=sinf(b),cb=cosf(b);
        projected.Reset();depth.Reset();
        projected.Reserve(Points.Num());depth.Reserve(Points.Num());
        auto camera=[&](FVector3f q,float& d){
            float x=ca*q.X-sa*q.Y,z=sa*q.X+ca*q.Y;
            d=z*cb+q.Z*sb;
            return center+P(x,-q.Z*cb+z*sb)*(r/(1.f-d*.16f));
        };
        p.Light(center,r*1.65f,r*1.65f,tint,.095f,false,64);
        p.Light(center+P(-.28f*r,.1f*r),r,r,0x196ff8,.22f,false,48);
        p.Light(center+P(.52f*r,-.25f*r),r*.89f,r*.89f,0x8148f2,.17f,false,48);
        if(mode==2){
            for(int j=0;j<4;j++){
                P prev(0,0);
                float phi=j*PI/4+phase*.06f+yaw;
                for(int i=0;i<=170;i++){
                    float rot=i*TWO_PI/170+phase*(1.3f+.11f*j),k=1-i/170.f;
                    P v=center+Orbit(rot,r*1.18f,r*.35f*(1+.3f*cosf(b*4)),phi);
                    if(i==0){p.Glow(v,5,tint);p.Light(v,35,2,White,.45f);}
                    else p.Line(prev,v,j%2?tint:0x88bcff,.25f+.7f*powf(k,4),1+2*powf(k,6));
                    prev=v;
                }
            }
            p.Light(center,r*.55f,r*.55f,0xff9052,.85f,false,40);
        }
        for(const Particle& v:Points){
            float z;
            projected.Add(camera(v.Pos,z));depth.Add(z);
        }
        auto shade=[&](int i){return Points[i].Pos.Z+depth[i]*.26f>.05f?tint:(mode==2?Gold:0x799afa);};
        for(auto e:Segments){
            float d=FMath::Clamp(depth[e.X]+.45f,.08f,1.f);
            p.Line(projected[e.X],projected[e.Y],shade(e.X),.1f+.48f*d,mode==1?1.35f:1.08f);
        }
        int i=0;
        for(auto v:projected){
            const auto& pt=Points[i];float near=FMath::Clamp(.56f+depth[i]*.53f,.16f,1.f);
            float wave=FMath::Max(0.f,cosf(pt.Pos.Z*6-phase*1.6f));
            float square=wave*wave,power=square*square;
            float sweep=power*power*square;
            float size=pt.Size*(.63f+near*.54f+sweep*.45f)*zoom;
            p.Light(v,size*1.65f,size*1.65f,shade(i),near*(pt.Type==1?.48f:1.f),false,5);
            if(pt.Type==2)p.Glow(v,1.6f+1.5f*sweep,tint,near);
            else if(i%4==0||sweep>.7f)p.Light(v,size*.55f,size*.55f,White,.8f*near,true,5);
            i++;
        }
        // Short luminous trails on the surface, rather than thousands of
        // separate animation objects. Depth modulates the trail brightness.
        for(int j=0;j<14;j++){
            const float omega=phase*(.38f+.04f*(j%4))*(j%3==0?-1:1)+j*1.73f;
            P prev(0,0);
            for(int k=0;k<32;k++){
                float z,tail=1-k/32.f,u=omega-.016f*k;
                float v=mode==1?j*1.94f+u*2:.58f+j*.14f;
                auto point=Shape(mode,u,v)*1.025f;
                P at=camera(point,z);
                const float light=FMath::Clamp(z+.57f,.08f,1.f);
                if(k)p.Line(prev,at,tint,light*tail*tail,2.1f);
                else{
                    p.Glow(at,3.3f,tint,light);
                    p.Light(at,24,1,tint,.84f*light);
                    p.Light(at,19,19,tint,.24f*light);
                }
                prev=at;
            }
        }
        if(mode==2){p.Glow(center,12,Gold);p.Light(center,115,2.5f,0xffcfa9,.94f);}
        if(mode==0){
            for(int k=0;k<7;k++){
                float theta=phase*.28f+k*.82f;
                P here=center+Orbit(theta,1.08f*r,.29f*r,-.39f);
                p.Light(here,18,18,tint,.18f);
                p.Glow(here,1.7f,tint);
                p.Ring(center,r*1.08f,r*.29f,-.39f,tint,.48f,1.15f,theta-.46f,.46f);
            }
        }
        for(int j=0;j<3;j++){
            const float angle=-.2f+j*.41f+.07f*sinf(phase*.19f);
            p.Ring(center,1.29f*r,1.16f*r,angle,tint,.19f,1,j*2+phase*.075f,1.6f);
            p.Glow(center+Orbit(j*2+phase*.075f,1.29f*r,1.16f*r,angle),2,tint);
        }
    }
};
}
