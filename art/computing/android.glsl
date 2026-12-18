// Stellar Mind. Coordinates follow the neck pivot. Each layer has an
// independent distance field so that the crown can move over the couplers.
float tilt,yaw,fov;
vec2 offset;
float smin(float a,float b,float k) {
    float h=max(k-abs(a-b),0.)/k;return min(a,b)-h*h*k*.25;
}
float smax(float a,float b,float k){return -smin(-a,-b,k);}
vec2 nearMat(vec2 a,float d,float m){return a.x<d?a:vec2(d,m);}
float ell(vec3 p,vec3 r) {
    vec3 q=p/r;
    float k=length(q);
    return k*(k-1.)/max(.001,length(q/r));
}
vec3 local(vec3 p){
    p.y+=.31;
    p.xy=rot(-tilt)*p.xy;
    p.y-=.31;
    p.xz=rot(-yaw)*p.xz;
    return p;
}
vec2 temple(vec3 p){return p.xy+vec2(.243,.167);}
float disk(float d,float z,float r,float center,float h,float bevel){
    return smax(d-r,abs(z-center)-h,bevel);
}
// A narrow optical slit and a suspended lattice form the face.
float planeSide(vec3 p) {
    return max(max(p.x+.45*p.z-1.034,.873*p.z+.36*p.x-.771),.22*p.z+p.x-.972);
}
float brow(vec3 p) {return p.y-.062+.04*p.z+.53*max(.50-p.x,0.);}
float cheek(vec3 p) {return p.y+.185+.19*max(.48-p.x,0.)-.30*max(0.,p.x-.76);}
float jaw(vec3 p){return max(-p.y-.964,-p.y-.606-.60*p.x);}
float silhouette(vec3 p,float skull){
    float face=ell(p-vec3(.288,-.164,0.),vec3(.619,.713,.63));
    float jawline=ell(p-vec3(.259,-.449,0.),vec3(.541,.405,.553));
    float chin=ell(p-vec3(.592,-.753,0.),vec3(.266,.205,.302));
    float d=smin(smin(skull+.018,face,.112),smin(jawline,chin,.185),.136);
    d=smax(d,-.646-p.y-.529*p.x,.065);
    vec3 q=p-vec3(.89,-.217,0.);
    q.xy=rot(-.54)*q.xy;
    float nose=ell(q,vec3(.098,.274,.102));
    nose=smax(nose,-p.y-.359+(p.x-.938)*.26,.016);
    d=smin(d,nose,.043);
    float lips=ell(p-vec3(.828,-.507,0.),vec3(.091,.049,.216));
    lips=smin(lips,ell(p-vec3(.829,-.572,0.),vec3(.07,.055,.189)),.013);
    d=smin(d,lips,.047);
    d+=.024*bell((p.y+.533-.15*p.z*p.z)/.012)*bell(p.z/.21);
    return d;
}
vec2 head(vec3 p){
    p.z=abs(p.z);
    vec3 q=p-vec3(-.092,.108,0.);
    vec2 m=vec2(4.,0.);
    float shell=ell(q,vec3(1.085,1.032,.81));
    float curve=ell(q-vec3(.34,-.436,0.),vec3(.748,.725,.686));
    float roundFace=smin(shell,curve,.133);
    float corner=planeSide(p);
    float j=jaw(p);
    float front=smax(roundFace,corner,.042);
    float trace=silhouette(p,shell);
    m=vec2(trace,1.);
    // Radially stepped segments float above the crown.
    float b=brow(p);
    float top=smax(front-.063,-b,.012);
    float v=p.x-.36*p.y;
    top+=.014*bell((v-.28)/.009);
    top+=.008*bell((v-.32)/.006);
    top+=.017*bell((p.z-.226)/.009)*smoothstep(.23,.41,p.y);
    top+=.035*bell((v+.619)/.018);
    top=smax(top,-.197-.44*p.z-.43*p.x-.79*p.y,.016);
    m=nearMat(m,top,2.);
    // Optical cavity, with a bevel above and below the sensor.
    float vis=smax(front-.015,max(b,-cheek(p)),.013);
    vis=smax(vis,-p.x+.003-.26*p.y,.012);
    m=nearMat(m,vis,3.);
    float panel=smax(trace-.051,cheek(p),.012);
    panel=smax(panel,-.36-p.y-.304*p.x+.69*max(0.,p.x-.451),.011);
    panel=smax(panel,p.x+.17*p.z-.96-.61*p.y,.012);
    panel=smax(panel,.44-p.z,.018);
    m=nearMat(m,panel,4.);
    float brace=p.y+.419+.52*p.x-.738*max(.0,p.x-.475);
    float part=smax(trace-.047,max(j,brace),.017);
    part=smax(part,max(p.x+.36*p.z-.916,-p.x-.102),.016);
    part=smax(part,-p.y-.52-p.x*.989,.015);
    part=smax(part,.261-p.z,.01);
    m=nearMat(m,part,5.);
    // Concentric azimuth drive, set into the junction of the plates.
    vec2 te=temple(p);
    float hub=length(te),z=p.z;
    if(hub<.62&&z>.33){
        float d0=disk(hub,z,.351,.743,.112,.026);
        float d1=disk(hub,z,.303,.852,.032,.009);
        float d2=disk(hub,z,.247,.886,.024,.013);
        float d3=disk(hub,z,.174,.909,.014,.009);
        float rim=smax(disk(hub,z,.333,.868,.052,.009),.283-hub,.008);
        float bezel=smax(disk(hub,z,.217,.907,.038,.008),.188-hub,.006);
        float d4=disk(hub,z,.084,.922,.014,.006);
        float mech=min(min(d0,d1),min(min(d2,d3),min(d4,min(rim,bezel))));
        m=nearMat(m,mech,6.);
    }
    return m;
}
// Coaxial bundles pinned at the base of the head fan out like optical fibres.
vec2 body(vec3 p) {
    if(p.y>-.29)return vec2(.4,0.);
    float u=-p.y-.34;
    vec2 q=p.xz;
    q.x+=.093+.19*u;
    float r=length(q);
    float base=(r-.242-.078*u);
    vec2 m=vec2(base+.013*cos(p.y*61.),7.);
    float a=atan(q.y,q.x);
    for(int i=0;i<3;++i){
        float k=float(i),j=15.+6.*k;
        float radius=.334+.107*k+.11*sq(u)*(.91+k*.59);
        float bend=(.06+.071*k)*u*(.71+sin(a*3.+phase)*.57);
        float angle=a+.31*u+bend;
        float id=floor(angle*j/tau+.5);
        float phi=id*tau/j;
        float var=.5+.5*cos(phi*8.+k*2.);
        float d=length(q-radius*vec2(cos(phi-.31*u-bend),sin(phi-.31*u-bend)));
        float t=.008+.013*var+.018*step(.91,var);
        float wire=smax(d-t,p.y+.38+.077*k,.008)*.73;
        m=nearMat(m,wire,8.+k);
    }
    return m;
}
vec2 model(vec3 p){
    vec2 m=vec2(10.,0.);
    if(p.y>-1.32)m=head(local(p));
    if(p.y<-.28&&p.y> -2.55){
        vec2 b=body(p); if(b.x<m.x)m=b;
    }
    return m;
}
vec3 normal(vec3 p) {
    vec2 k=vec2(1.,-1.)*.0015;
    return normalize(k.xyy*model(p+k.xyy).x+k.yyx*model(p+k.yyx).x+
                     k.yxy*model(p+k.yxy).x+k.xxx*model(p+k.xxx).x);
}
float occlusion(vec3 p,vec3 n) {
    float occ=0.;
    for(int i=0;i<4;i++){
        float h=.023*exp2(float(i)*1.3);
        occ+=max(0.,1.-model(p+h*n).x/h);
    }
    return exp(-occ*.83);
}
vec3 studio(vec3 r,float rough) {
    vec3 q=r;
    q.xy=rot(-.18-.11*sin(phase))*q.xy;
    vec3 refl=vec3(.018,.037,.068)*(.5+.4*r.y);
    refl+=vec3(.11,.33,.66)*bell((r.x+.79)/(.035+rough*.19));
    refl+=vec3(.048,.46,.82)*bell((r.x+.93)/(.089+rough*.2))*1.5;
    refl+=vec3(.065,.185,.31)*bell((q.y-.49)/(.027+rough*.09))*(1.+r.z);
    refl+=vec3(.41,.61,.78)*bell((q.y-.71)/(.083+rough*.15))*sat(r.z+.45)*1.3;
    refl+=ice*bell((q.y+.66)/(.016+rough*.04))*.38;
    refl+=vec3(.85,.41,.165)*bell(length(r-vec3(.942,.319,-.115))/(.21+.22*rough))*2.;
    refl+=vec3(.6,.28,.09)*bell((q.y+.02)/(.022+rough*.06))*pow(sat(q.x),3.)*1.53;
    refl+=vec3(.24,.38,.48)*bell((q.x-.35)/(.014+rough*.05))*sat(q.z+.14)*.48;
    return refl;
}
vec3 lattice(vec2 p,float amount){
    vec2 uv=p*vec2(13.,15.);
    float row=floor(uv.y);
    float h=fract(uv.y);
    float k=mod(row,2.)*.5;
    vec2 cell=vec2(fract(uv.x+k+.5)-.5,h);
    float a=length(cell);
    float b=length(vec2(.5-abs(cell.x),1.-h));
    float d=min(a,b);
    vec4 rnd=hash2(vec2(floor(uv.x+k+.5),row)+17.);
    float beam=abs(abs(cell.x)-.5*h);
    float phase1=phase*2.+uv.x*.50+.27*uv.y;
    float glow=.32+.68*pow(.5+.5*cos(phase1),5.);
    float grid=.48*bell(beam/.021)+.33*bell((h-.02)/.022)+.29*bell((h-.50)/.032)*step(.7,rnd.z);
    float light=bell(d/.067)+.22*bell(d/.141);
    vec3 c=blue*grid*.35+mix(ice,white,.36)*light*(.72+1.8*glow);
    vec2 data=fract(uv*vec2(4.,3.))-.5;
    vec4 star=hash2(floor(uv*vec2(4.,3.))+158.);
    c+=ice*.83*bell(length(data)/.117)*step(.665,star.z);
    return c*amount*(.57+glow);
}
vec3 shade(vec3 pt,vec3 rd,float id,vec3 n,float ao) {
    vec3 p=id>=7.?pt:local(pt);
    p.z=abs(p.z);
    vec3 albedo=vec3(.041,.073,.118);
    vec3 light=vec3(0.);
    float metal=.84,rough=.28;
    float scuff=noise3(p*213.);
    float v=p.x-.36*p.y;
    vec2 te=temple(p);
    float d=length(te);
    float a=atan(te.y,te.x)/tau;
    vec2 arc=vec2(atan(p.z,p.x+.082),asin(clamp((p.y-.108)/1.058,-.986,.986)));
    if(id==1.){
        albedo*=.31;
        float f=.44+.44*smoothstep(.41,.789,p.x);
        light+=ice*bell(abs(n.z)/.26)*.84;
        light+=lattice(vec2(p.z-p.x*.85,p.y)*1.36,f);
        light+=blue*(.58*bell((d-.418)/.0024)+.42*bell((d-.429)/.0031))*step(.11,fract(12.*a+phase/tau));
        light+=ice*bell((d-.51)/.008)*step(.59,fract(a*120.))*.27;
    }else if(id==2.){
        // Dark glass threaded with a star chart, with a layered front rim.
        float seam=abs(v-.278);
        float rim=brow(p);
        float grid=(.27+.73*smoothstep(.064,.21,seam))*(.47+.53*smoothstep(.24,.79,noise3(p*4.)));
        albedo=vec3(.016,.036,.067);
        if(seam<.045)albedo=vec3(.018,.044,.062);
        if(rim<.068)albedo=vec3(.22,.36,.52);
        light+=lattice(arc,grid*(.67-.42*smoothstep(.67,.91,p.x)));
        light+=blue*(.88*bell((rim-.026)/.003)+.29*bell((rim-.06)/.003));
        light+=ice*bell((seam-.065)/.004)*step(.3,fract(p.y*36.))*.87;
        light+=ice*bell((seam-.036)/.0028)*.85;
    }else if(id==3.){
        albedo=vec3(.006,.014,.029);rough=.06;
        float axis=p.y+.084+.124*(.78-p.x)+.12*max(.447-p.x,0.);
        float focusX=.82+.047*cos(phase);
        float g=bell((p.x-focusX)/.066);
        float open=.22+.78*(1.-bell((cos(phase-.75)-1.)/.0041));
        float beam=bell(axis/(open*(.009+.019*g)))*smoothstep(.317,.76,p.x);
        light+=vec3(.073,.95,1.)*(beam*(.91+g*3.64)+.32*bell(axis/.053)*g);
        light+=blue*bell((cheek(p)-.019)/.004)*.92;
        light+=ice*bell((brow(p)+.039)/.0019)*.4;
    }else if(id==4.||id==5.){
        albedo=vec3(.064,.112,.17);
        float band=id==4.?cheek(p)+.037:jaw(p)+.062;
        float arc2=p.y+.422+.52*p.x-.738*max(p.x-.475,0.);
        light+=ice*(.69*bell(band/.0037)+.79*bell((d-.39)/.0043));
        light+=gold*bell((d-.426)/.005)*step(.47,fract(a*63.))*.64;
        if(id==4.) {
            albedo+=vec3(.09,.16,.16)*smoothstep(-.13,-.11,band);
            light+=blue*bell((band+.054)/.004)*.19;
        }else {
            albedo*=.76;
            light+=blue*.39*bell((arc2+.074)/.003);
            light+=ice*bell((arc2+.13)/.024)*step(.71,fract(49.*p.x))*.57*step(p.x,.49);
        }
    }else if(id==6.){
        float v=a+phase/tau;
        albedo=vec3(.012,.027,.057);metal=.93;rough=.11;
        if(d>.315||d<.218&&d>.183)albedo=vec3(.45,.214,.073);
        if(d>.274&&d<.315)albedo=vec3(.133,.22,.36);
        if(d>.25&&d<.282)albedo+=vec3(.16)*step(.0014,tick(a,76.)*d);
        light+=blue*(.72*bell((d-.344)/.003)+.63*bell((d-.242)/.003));
        light+=ice*(bell((d-.299)/.003)*step(.183,fract(v*3.))*.92+bell((d-.178)/.004)*step(.08,fract((a-phase/tau)*2.))*1.17);
        light+=gold*bell((d-.325)/.003)*step(.75,fract((a+phase/tau)*4.))*1.13;
        light+=blue*bell((d-.216)/.008)*step(.32,fract((a-phase/tau)*56.))*.27;
        light+=gold*bell((d-.112-.015*cos(phase*3.))/.0021)*.87;
        light+=ice*bell((d-.136)/.007)*step(.57,fract(a*85.))*.67;
        light+=ice*bell((d-.085)/.002)*1.34;
        light+=lattice(te*2.,.46)*(1.-smoothstep(.09,.114,d));
        light+=vec3(.52,1.,1.)*bell(d/.027)*(2.64+pulse*1.85);
        light+=blue*bell(d/.085)*(.33+pulse*.34);
        light+=white*.67*bell((d-.247)/.003)*bell(tick(v*.5,2.)/.15);
    }else{
        albedo=vec3(.024,.047,.07);
        float wire=atan(abs(p.z),p.x+.093+.19*(-p.y-.34));
        float lit=cos(wire*7.+id*4.);
        float reach=smoothstep(-2.,-.5,p.y);
        if(id>7.){
            if(lit>.26)albedo=vec3(.10,.13,.18);
            if(lit<-.49)albedo=vec3(.48,.216,.074);
            float sparkle=pow(.5+.5*sin(phase*4.+wire*4.-p.y*6.7),12.);
            light+=mix(blue,ice,.39)*(.05+.62*sparkle)*smoothstep(.27,.95,lit);
        }else light+=blue*bell(cos(p.y*36.)/.19)*.09;
        light*=reach;
    }
    rough*=.93+.16*scuff;
    vec3 r=reflect(rd,n);
    float fres=pow(sat(1.-dot(-rd,n)),3.);
    vec3 key=normalize(vec3(.88,.57+.14*sin(phase),-.42));
    vec3 fill=normalize(vec3(-.78,.36,-.69));
    vec3 k=vec3(1.,.69,.35)*pow(sat(dot(key,n)),1.2)*(1.24+.48*pulse);
    vec3 b=vec3(.043,.49,1.)*sat(dot(n,fill))*1.33;
    vec3 amb=vec3(.13,.29,.49)*sat(dot(n,normalize(vec3(.38,.76,.47))))*.77;
    vec3 c=albedo*(1.-.58*metal)*(.025+k+b+amb);
    vec3 spec=mix(vec3(.025),albedo,metal);
    c+=studio(r,rough)*mix(spec,white,fres);
    c+=fres*(k+b)*.81;
    float grain=noise3(p*vec3(7.,79.,318.));
    c*=.86+.154*scuff+.10*grain;
    c+=blue*.19*bell((r.x+.26)/.026)*sat(r.z-.17)*sat(n.z);
    c+=vec3(.31,.64,1.)*fres*bell((n.y-.86)/.058);
    if(id>=7.)c*=.35;
    if(id==1.)c*=.047;
    if(id==2.)c*=.29;
    if(id==4.||id==5.)c*=.56;
    return c*ao+light;
}
vec3 android(vec2 p,vec3 sky){
    tilt=.223+.207*focus+.026*sin(phase*2.);
    yaw=.264-.202*focus+.118*sin(phase);
    fov=.269+.037*focus;
    offset=vec2(-.346+.022*focus,-.022-.003*focus);
    vec3 ro=vec3(0.,0.,7.8);
    vec3 rd=normalize(vec3((p-offset)/fov,-ro.z));
    float t=5.94;
    if(p.x>.195)return sky;
    for(int i=0;i<128;i++){
        vec3 pt=ro+t*rd;
        vec2 s=model(pt);
        if(s.x<.00042) {
            vec3 n=normal(pt);
            return shade(pt,rd,s.y,n,occlusion(pt,n));
        }
        t+=min(s.x,.45)*.81;
        if(t>9.44)break;
    }
    return sky;
}
