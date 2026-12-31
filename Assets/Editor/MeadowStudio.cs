using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using System.IO;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using R = UnityEngine.Random;

// All meshes in the saved scene are regular Unity assets. No runtime generator.
public sealed class MeadowStudio {
 const string Root="Assets/MeadowArt/";
 List<V> verts=new(), normals=new();
 List<Color> palette=new();
 List<int> tris=new();
 Material paint;
 Transform group;
 V up=V.up, right=V.right, fwd=V.forward;
 V P(float x,float y,float z)=>new V(x,y,z);
 float Rand(float a,float b)=>R.Range(a,b);
 Color C(int c,float v=1,float mode=.55f){
   Color a=new Color((c>>16)/255f,((c>>8)&255)/255f,(c&255)/255f).linear*v;
   a.a=mode;return a;
 }
 Color Mul(Color c,float a)=>new Color(c.r*a,c.g*a,c.b*a,c.a);
 void Vertex(V p,V n,Color c){tris.Add(verts.Count);verts.Add(p);normals.Add(n);palette.Add(c);}
 void Face(V a,V b,V c,Color ca,Color cb,Color cc,V hint,float blend=0,V center=default){
   V n=V.Cross(b-a,c-a).normalized;if(n==V.zero)return;
   if(V.Dot(n,hint)<0){(b,c)=(c,b);(cb,cc)=(cc,cb);n=-n;}
   V N(V x)=>blend>0?V.Lerp(n,(x-center).normalized,blend).normalized:n;
   Vertex(a,N(a),ca);Vertex(b,N(b),cb);Vertex(c,N(c),cc);
 }
 void T(V a,V b,V c,Color col,V hint,float blend=0,V center=default)=>Face(a,b,c,col,col,col,hint,blend,center);
 void Q(V a,V b,V c,V d,Color col,V hint,float blend=0,V center=default){
   T(a,b,c,col,hint,blend,center);T(a,c,d,col,hint,blend,center);
 }
 void Section(string name){
   group=new GameObject(name).transform;
 }
 GameObject Save(string label,bool shadow=true){
   var m=new Mesh{name=label,indexFormat=verts.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
   m.SetVertices(verts);m.SetColors(palette);m.SetNormals(normals);m.SetTriangles(tris,0);
   var go=new GameObject(label);go.transform.SetParent(group,false);
   var mesh=Store(m,label);
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var mr=go.AddComponent<MeshRenderer>(); mr.sharedMaterial=paint;mr.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off;
   verts.Clear();tris.Clear();palette.Clear();normals.Clear();return go;
 }
 A Store<A>(A a,string id) where A: Object {
   string path=Root+id+(a is Material?".mat":".asset"); A old=AssetDatabase.LoadAssetAtPath<A>(path);
   if(old==null){AssetDatabase.CreateAsset(a,path);return a;}
   EditorUtility.CopySerialized(a,old);EditorUtility.SetDirty(old);return old;
 }
 void Box(V p,V size,Color c,Quaternion rot=default){
   if(rot==default)rot=Quaternion.identity;
   V a=rot*right*size.x*.5f,b=rot*up*size.y*.5f,d=rot*fwd*size.z*.5f;
   void Side(V k,V u,V v)=>Q(p+k-u-v,p+k+u-v,p+k+u+v,p+k-u+v,c,k);
   Side(a,b,d);Side(-a,b,d);Side(b,d,a);Side(-b,d,a);Side(d,a,b);Side(-d,a,b);
 }
 void Loft(V p,Color c,int n,float smooth,params (float y,float x,float z,float dz)[] rings){
   V Pt(int j,int k){var r=rings[j];float a=k*PI*2/n;return p+P(r.x*Cos(a),r.y,r.z*Sin(a)+r.dz);}
   for(int j=1;j<rings.Length;j++){
     V mid=p+up*(rings[j].y+rings[j-1].y)*.5f+fwd*(rings[j].dz+rings[j-1].dz)*.5f;
     for(int k=0;k<n;k++){
       V a=Pt(j-1,k),b=Pt(j-1,k+1),d=Pt(j,k),e=Pt(j,k+1);
       V dir=(a+b+d+e)*.25f-mid;
       Q(a,b,e,d,c,dir,smooth,mid);
     }
   }
 }
 void Oval(V p,V rad,Color c,int n=16,int steps=10,float smooth=.69f){
   V Pt(int j,int k){float a=k*2*PI/n,b=j*PI/steps-PI*.5f;return p+P(rad.x*Cos(a)*Cos(b),rad.y*Sin(b),rad.z*Sin(a)*Cos(b));}
   for(int j=0;j<steps;j++)for(int k=0;k<n;k++){
     V a=Pt(j,k),b=Pt(j,k+1),d=Pt(j+1,k),e=Pt(j+1,k+1);
     Q(a,b,e,d,c,(a+b+e+d)*.25f-p,smooth,p);
   }
 }
 void Tube(V[] pts,float r,Color c,int n=10,bool loop=false){
   int count=pts.Length;
   V At(int i)=>pts[loop?(i+count)%count:Clamp(i,0,count-1)];
   V[,] rim=new V[count,n];
   V axis=(At(1)-At(-1)).normalized;
   V radial=V.Cross(axis,Abs(axis.z)>.9f?right:fwd).normalized;
   for(int j=0;j<count;j++){
     axis=(At(j+1)-At(j-1)).normalized;
     V second=V.Cross(axis,radial).normalized;
     radial=V.Cross(second,axis);
     for(int k=0;k<n;k++)rim[j,k]=At(j)+r*(radial*Cos(k*2*PI/n)+second*Sin(k*2*PI/n));
   }
   for(int j=0;j<(loop?count:count-1);j++){
     int l=(j+1)%count;V mid=(At(j)+At(l))*.5f;
     for(int k=0;k<n;k++){
       int b=(k+1)%n; V a=rim[j,k],d=rim[l,b];
       Q(a,rim[j,b],d,rim[l,k],c,(a+d)*.5f-mid);
       if(!loop&&j==0)T(At(j),a,rim[j,b],c,At(j)-At(l));
       if(!loop&&l==count-1)T(At(l),d,rim[l,k],c,At(l)-At(j));
     }
   }
 }
 void Rod(V a,V b,float r,Color c,int n=10)=>Tube(new[]{a,b},r,c,n);
 Color H(int code)=>C(code,1,1);
 void Hero(){
   Section("25+  |  Alpine rescue");
   Color skin=H(0xFF943D), teal=H(0x14627B),boots=H(0x58392C),sole=H(0x302932),ink=H(0x331F20),cream=H(0xFFE4AD);
   for(int s=-1;s<=1;s+=2){
     string side=s<0?"L":"R";V foot=P(.185f*s,0,.022f*s);
     Loft(foot,sole,16,.3f,(.004f,0,0,0),(.007f,.137f,.178f,.04f),(.046f,.144f,.187f,.04f),(.06f,.141f,.18f,.04f),(.061f,0,0,0));
     Loft(foot,boots,16,.24f,(.045f,.136f,.18f,.04f),(.095f,.142f,.182f,.04f),(.149f,.129f,.156f,.022f),(.18f,.126f,.129f,0),(.227f,.129f,.127f,0),(.23f,0,0,0));
     Rod(foot+up*.192f,foot+up*.239f,.139f,H(0x734935),16);
     Rod(foot+up*.22f,foot+up*.48f-right*s*.038f,.125f,H(0x494350),16);
     Save("Boot and leg "+side);
   }
   Loft(V.zero,H(0x383444),24,.22f,(.35f,0,0,0),(.37f,.264f,.209f,0),(.448f,.355f,.274f,0),(.57f,.38f,.29f,0),(.62f,0,0,0));
   Loft(V.zero,teal,24,.26f,(.503f,0,0,0),(.506f,.369f,.287f,0),(.58f,.397f,.317f,.002f),(.717f,.395f,.326f,.01f),(.852f,.363f,.305f,0),(.96f,.322f,.266f,0),(1.02f,.234f,.221f,0),(1.03f,0,0,0));
   Rod(up*.515f,up*.55f,.01f,teal);
   Save("Parka");
   for(int s=-1;s<=1;s+=2){
      V arm=P(s*.287f,.882f,-.003f),elbow=P(s*.452f,.715f,.012f),end=P(s*.477f,.60f,.04f);
      Tube(new[]{arm,P(s*.374f,.814f,.0f),elbow,end},.112f,teal,16);Oval(arm,V.one*.113f,teal);
      Rod(elbow*.33f+end*.67f,end,.117f,H(0x103E50),16);
      Oval(end+P(.003f*s,-.06f,.022f),P(.117f,.132f,.122f),skin);
      Oval(end+P(-.052f*s,-.058f,.114f),P(.053f,.068f,.058f),skin,12,7);
      Save("Sleeve and hand "+(s==-1?"L":"R"));
   }
   Loft(V.zero,skin,28,.2f,(.946f,.255f,.212f,0),(1.048f,.294f,.253f,0),(1.216f,.263f,.238f,0),(1.315f,.239f,.21f,0),(1.35f,0,0,0));
   foreach(int s in new[]{-1,1}){
     Oval(P(.272f*s,1.124f,0),P(.069f,.087f,.079f),skin);
     Oval(P(.066f*s,1.185f,.231f),P(.018f,.033f,.014f),ink,12,8);
     Box(P(.069f*s,1.225f,.235f),P(.106f,.025f,.029f),ink,Quaternion.Euler(0,s*11,s*4));
   }
   var nose=P(0,1.11f,.277f);
   Rod(nose-right*.083f,nose+right*.083f,.053f,H(0xF77A30),16);
   foreach(int s in new[]{-1,1})Oval(nose+right*.081f*s,V.one*.053f,H(0xF77A30));
   Save("Face");
   Loft(V.zero,cream,24,.12f,(.915f,.294f,.26f,0),(.945f,.35f,.305f,0),(.997f,.344f,.294f,0),(1.019f,.306f,.268f,0),(1.028f,0,0,0));
   Loft(V.zero,H(0xFFEAC3),24,.1f,(.986f,.304f,.269f,0),(1.018f,.335f,.297f,-.005f),(1.067f,.321f,.286f,0),(1.078f,.292f,.253f,0),(1.078f,0,0,0));
   Save("Buff");
   Color helmet=H(0xE43B22);
   Loft(V.zero,H(0x602725),28,.17f,(1.245f,0,0,0),(1.247f,.307f,.283f,0),(1.278f,.31f,.29f,0),(1.278f,0,0,0));
   Loft(V.zero,helmet,28,.21f,(1.265f,0,0,0),(1.267f,.322f,.297f,0),(1.293f,.322f,.30f,0),(1.334f,.306f,.284f,0),(1.398f,.276f,.251f,0),(1.454f,.221f,.201f,0),(1.492f,.147f,.135f,0),(1.509f,.072f,.066f,0),(1.51f,0,0,0));
   foreach(int s in new[]{-1,1})foreach(int dir in new[]{-1,1}){
     V vent=P(s*.175f,1.342f,dir*.220f);
     Rod(vent,vent+P(-s*.009f,.026f,-dir*.009f),.0175f,ink,10);
   }
   Save("Helmet");
   for(int k=-1;k<=1;k++){
     V[] rope=new V[48];
     for(int j=0;j<48;j++){
        float a=j*PI/24, x=Cos(a);
        rope[j]=P(.362f*x+.053f*Max(0,x)+k*.017f,.782f-.2f*x-.052f*Sin(a)*Sin(a)+k*.048f,(.353f+.021f*Sin(a)*Sin(a))*Sin(a));
     }
     Tube(rope,.026f,H(0xFFB034),10,true);
   }
   foreach(int s in new[]{-1,1})Box(P(-.157f,.812f,s*.34f),P(.074f,.16f,.066f),boots,Quaternion.Euler(0,s*20,-32));
   Save("Climbing rope");
   PrefabUtility.SaveAsPrefabAssetAndConnect(group.gameObject,"Assets/MeadowArt/Explorer25.prefab",InteractionMode.AutomatedAction);
   group.position=P(-.84f,0,0);group.rotation=Quaternion.Euler(0,16,0);
 }

 float Ht(float x,float z){
   float edge=SmoothStep(0,1,(Abs(x)-3)/7);
   float hills=Max(0,Abs(x)-4)*(.31f+.13f*Cos(.26f*z+x*.09f))+edge*(.48f*Sin(.69f*x+z*.32f)+.25f*Cos(.7f*z));
   float d=SmoothStep(0,1,(Sqrt(x*x*.53f+z*z)-1.3f)/5);
   return hills+d*(.23f*Sin(x*.56f+z*.38f)+.18f*Sin(z*.62f)-.049f*z)-1.94f*SmoothStep(0,1,(z-11)/5);
 }
 V Ground(float x,float z)=>P(x,Ht(x,z),z);
 float Path(float z)=>1.94f+1.35f*Sin(.51f*z+.68f);
 void Field(){
   Section("01  |  The meadow");
   const int nx=156,nz=130;
   var vs=new V[nx,nz];var cs=new Color[nx,nz];
   for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
      float x=(i-78+Rand(-.31f,.31f))*.244f,z=(j-57+Rand(-.31f,.31f))*.244f;
      V v=Ground(x,z);vs[i,j]=v;
      float grass=PerlinNoise(32+x*.29f,22+z*.25f)*.72f+.28f*PerlinNoise(x*.68f,43+z*.66f);
      float t=Clamp01(1.65f*grass-.27f+.11f*Sin(x*1.9f-z*.6f));
      Color col=Color.Lerp(C(0x438C46),C(0xBCCE44),t);
      float trail=Abs(x-Path(z))+.16f*Sin(z*3+x);
      float width=.63f+.15f*Sin(2.5f*z);
      col=Color.Lerp(col,Color.Lerp(C(0xCD965E),C(0xECCD91),grass),SmoothStep(0,1,(width+.21f-trail)*3.8f));
      float shade=1-.3f*Exp(-2.7f*(v+right*.84f).sqrMagnitude);
      foreach(int s in new[]{-1,1}){
        shade-=.33f*Exp(-.39f*(v-P(s*4.68f,0,2.7f)).sqrMagnitude);
        shade-=.35f*Exp(-1.3f*(v-P(s*3.83f,0,1.8f)).sqrMagnitude);
      }
      foreach(int s in new[]{-1,1}){
        V contact=P(-.84f+.185f*s,0,.025f);
        shade-=.64f*Exp(-21*(v-contact).sqrMagnitude);
      }
      cs[i,j]=Mul(col,shade*Rand(.967f,1.033f));
   }
   for(int i=1;i<nx;i++)for(int j=1;j<nz;j++){
     Face(vs[i,j],vs[i-1,j],vs[i-1,j-1],cs[i,j],cs[i-1,j],cs[i-1,j-1],up);
     Face(vs[i,j],vs[i,j-1],vs[i-1,j-1],cs[i,j],cs[i,j-1],cs[i-1,j-1],up);
   }
   Save("Pasture");
   for(int i=0;i<1800;i++){
     float x=Rand(-10,10),z=Rand(-7,14);
     if(Abs(x-Path(z))<.75f|| (x+.83f)*(x+.83f)+z*z<.68f)continue;
     V p=Ground(x,z)-up*.012f;
     bool flowers=R.value<.086f;
     Color blade=C(R.value<.5f?0x86B832:0xC5D54D);
     for(int k=0;k<4;k++){
        V start=p+P(Rand(-.11f,.11f),0,Rand(-.11f,.11f));
        float h=Rand(.042f,.123f);
        V top=start+P(Rand(-.08f,.08f),h,Rand(-.06f,.06f));
        Vertex(start-right*.016f,up,Mul(blade,.72f));Vertex(start+right*.016f,up,Mul(blade,.72f));Vertex(top,up,Mul(blade,1.21f));
        if(flowers&&k<2){
          V tip=top+up*.06f;Rod(start,tip,.006f,C(0x618431),4);
          Color bloom=C(R.value<.4f?0xFFBF15:0xFFF5C8);
          for(int u=0;u<5;u++){
             V Pet(float a)=>tip+P(.047f*Cos(a),.019f+.019f*Sin(a),.045f*Sin(a));
             T(tip,Pet(1.257f*u),Pet(1.257f*u+1.15f),bloom,up);
          }
          Oval(tip+up*.01f,P(.018f,.013f,.018f),C(0xFFAA12),5,3,0);
        }
     }
   }
   Save("Buttercups and grass",false);
 }
 void Rock(V p,V scale,int tint=0x9299A0){
   const int n=7;V[] a=new V[n],b=new V[n],c=new V[n];float shift=Rand(-.3f,.3f);
   for(int k=0;k<n;k++){
      float t=k*PI*2/n+shift;V v=P(Cos(t)*scale.x,0,Sin(t)*scale.z)*Rand(.83f,1.12f);
      a[k]=p+v-up*scale.y*.53f;
      b[k]=p+v*.92f+up*scale.y*Rand(.36f,.83f);
      c[k]=p+v*Rand(.48f,.78f)+up*scale.y*(1+shift*Cos(t));
   }
   for(int k=0;k<n;k++){
     int j=(k+1)%n;V outwards=b[k]+b[j]-p*2;
     Q(a[k],b[k],b[j],a[j],C(tint,Rand(.65f,.93f)),outwards);
     Q(b[k],c[k],c[j],b[j],C(tint,Rand(.92f,1.25f)),outwards+up*scale.y);
     T(c[k],c[j],p+up*scale.y,C(tint,1.24f),up);
   }
 }
 void Fir(V p,float h){
   Rod(p-up*.19f*h,p+up*h*.77f,.041f*h,C(0x66412D),7);
   float angle=Rand(0,PI),w=h*Rand(.177f,.24f);
   Color baseTint=Color.Lerp(C(0x155348),C(0x88AB38),Rand(.01f,.78f));
   for(int k=0;k<3;k++){
     float height=h*(.225f+.196f*k);V peak=p+up*h*(.67f+.174f*k);
     V Pt(int j){float a=j*.785398f+angle;return p+up*(height+.046f*h*Sin(a*3))+P(Cos(a),0,Sin(a))*w*(1-.18f*k);}
     for(int j=0;j<8;j++){
       V a=Pt(j),b=Pt(j+1);
       Face(a,b,peak,Mul(baseTint,.68f+k*.26f),Mul(baseTint,.68f+k*.26f),Mul(baseTint,1.48f+k*.71f),a+b-p*2);
       T(a,b,p+up*(height-.03f*h),Mul(baseTint,.92f),-up);
     }
     angle+=.6f;
   }
 }
 void Grove(){
   for(int s=-1;s<=1;s+=2){
     for(int k=0;k<70;k++){
       float x=s*Rand(5,18),z=Rand(-10,16),a=Rand(.3f,1.65f);
       Rock(Ground(x,z)-up*.15f,P(a,a*Rand(.4f,1.12f),a*.86f));
     }
     for(int k=0;k<100;k++){
       float z=Rand(-7,13),x=Path(z)+s*Rand(.42f,.98f),a=Rand(.026f,.14f);
       Rock(Ground(x,z),P(a,a*.36f,a*.71f),0xCAAA7E);
     }
     Rock(Ground(s*3.96f,s==1?2.6f:1.8f),s==1?P(1.24f,.84f,.81f):P(.94f,.68f,.74f),0xA6A299);
     Rock(Ground(s*3.25f,s==1?2.3f:1.55f),s==1?P(.61f,.26f,.56f):P(.47f,.35f,.43f));
   }
   Save("Granite");
   for(int s=-1;s<=1;s+=2){
     Fir(Ground(s*5.25f,s==-1?2.75f:4.46f),s==-1?5.8f:4.84f);
     Fir(Ground(s*5.82f,s==1?7.25f:6.1f),s==1?2.6f:4.1f);
     for(int i=0;i<58;i++){
       float z=Rand(-10,16),x=s*Rand(6.6f,19);
       Fir(Ground(x,z),Rand(1.6f,6.8f));
     }
   }
   Save("Norway spruce");
 }
 void Cliffs(){
   Section("02  |  Spillway");
   for(int s=-1;s<=1;s+=2){
     for(int k=0;k<17;k++){
       float z=13+k*3.5f,x=s*(11f+z*.14f+3*Sin(z*.255f+s)),h=Rand(4.8f,8)+.109f*z;
       Rock(P(x,-4,z),P(Rand(3,6),h,4.6f),0x667789);
       Rock(P(x,h-4.64f,z),P(3.07f,.87f,3.05f),0x629337);
       for(int j=0;j<6;j++)Fir(P(x+Rand(-2.5f,2.5f),h-4.45f,z+Rand(-1.5f,1.5f)),Rand(2,5));
     }
   }
   Save("Valley walls");
   Box(P(0,-2.6f,42),P(84,.18f,65),C(0x28B1C6));
   for(int i=0;i<270;i++){
      float z=Rand(14,60);
      Box(P(Rand(-18,18),-2.497f,z),P(Rand(.2f,2.8f),.026f,Rand(.05f,.44f)),C(R.value<.63f?0x73DEDB:0x269CB9));
   }
   Save("Reservoir",false);
   V dam=P(8,-2.55f,64);
   Box(dam+up*4.4f,P(68,18,4),C(0x9C9FA6));
   Box(dam+P(0,13.6f,-.25f),P(68,.51f,5),C(0xE8DECE));
   for(int i=-7;i<=7;i++){
     V p=dam+right*(i*4);
     Box(p+P(0,5,-2.31f),P(.85f,16.6f,1.43f),C(0xC6BCC1));
     Box(p+P(.518f,5,-2.28f),P(.23f,15.9f,.82f),C(0x666774));
     Box(p+P(2f,12.98f,-2.09f),P(3.17f,.32f,.31f),C(0x626B74));
     if(i==-3||i==3){
       Box(p+P(0,6.25f,-2.9f),P(2.8f,18.8f,3.32f),C(0xCBC4BD));
       Box(p+P(0,15.7f,-2.9f),P(3.25f,.35f,3.75f),C(0xF2E3CB));
       for(int k=-1;k<=1;k++)Box(p+P(k*.64f,14.6f,-4.6f),P(.35f,.72f,.15f),C(0x27384E));
     }
     if(i>=-3&&i<3){
       Box(p+P(2,10.62f,-2.2f),P(3.25f,3.6f,.57f),C(0x36475D));
       if(i==-2||i==0||i==1){
         for(int j=0;j<9;j++){
            float a=j/9f,b=(j+1)/9f;
            V Spill(float t,float side)=>p+P(2+side*(1.11f+t*.49f),10-10.1f*t,-2.52f-2.95f*Sqrt(t));
            for(int r=0;r<7;r++){
                float e=r*2f/7f-1, w=e+2f/7f;
                Q(Spill(a,e),Spill(a,w),Spill(b,w),Spill(b,e),C(r%3==0?0xCEFFFF:0x86CAEF,.525f+j*.073f,.25f),-fwd);
            }
            Oval(p+P(2+Rand(-1.7f,1.7f),.15f,Rand(-7.4f,-6.25f)),P(1.1f,Rand(.44f,1.23f),1.5f),C(0xDBFFFF,1.31f,.25f),7,4,.25f);
         }
       }
     }
   }
   Save("Cascade dam");
 }

 void Peaks(){
   Section("03  |  High country");
   for(int j=0;j<23;j++){
     float ang=2*PI*j/23f;
     V p=P(Sin(ang),0,Cos(ang))*Rand(88,131);
     float h=Rand(20,47);
     if(j==0)h=22; if(j==22)h=33; if(j==1)h=39;
     V apex=p+up*h;
     V[] baseRing=new V[10],ridge=new V[10],snow=new V[10];
     for(int k=0;k<10;k++){
       V d=P(Sin(.62832f*k),0,Cos(.62832f*k));
       baseRing[k]=p+d*Rand(32,51)-up*6;
       ridge[k]=p+d*Rand(12,25)+up*h*Rand(.3f,.63f);
       snow[k]=V.Lerp(apex,ridge[k],Rand(.22f,.64f));
     }
     for(int k=0;k<10;k++){
       int m=(k+1)%10;
       V dir=baseRing[k]-p;
       T(baseRing[k],baseRing[m],ridge[k],C(0x365369),dir);
       T(ridge[k],baseRing[m],ridge[m],C(0x44677A),dir);
       Q(ridge[k],ridge[m],snow[m],snow[k],C(0x65728C),dir);
       T(snow[k],snow[m],apex,C(h>27?0xFFF5EC:0x65728C),dir);
     }
   }
   Save("Alps",false);
   for(int k=0;k<11;k++){
      float a=.59f*k-.42f; if(k==1)continue;
      V p=P(Sin(a)*76,k==0?22:Rand(14,26),Cos(a)*76);
      for(int j=-2;j<=2;j++){
        float h=(3-Abs(j))*Rand(.51f,1.24f);
        Oval(p+P(j*3.6f,.75f*h,0),P(5.24f,h,3.55f),C(0xFFFFFF,1.34f),10,6,.19f);
      }
   }
   Save("Cirrus",false);
   Box(V.zero,V.one*402,C(0xFFFFFF,1,0));Save("Sky",false);
 }
 void View(Camera camera,V pos,float pitch,float yaw,float fov){
   camera.transform.SetPositionAndRotation(pos,Quaternion.Euler(pitch,yaw,0));camera.fieldOfView=fov;
 }
 void MainView(Camera cam)=>View(cam,P(0,1.70f,-4.66f),1.54f,1.2f,45);
 void Frame(Camera cam,string filename){
   var target=RenderTexture.GetTemporary(5120,2880,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
   var prev=RenderTexture.active;
   cam.targetTexture=target;
   cam.Render();cam.Render();
   var small=RenderTexture.GetTemporary(2560,1440,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
   Graphics.Blit(target,small);
   RenderTexture.active=small;
   var png=new Texture2D(2560,1440,TextureFormat.RGB24,false,false);
   png.ReadPixels(new Rect(0,0,2560,1440),0,0);png.Apply();
   File.WriteAllBytes("Frames/"+filename+".png",png.EncodeToPNG());
   Object.DestroyImmediate(png);RenderTexture.active=prev;cam.targetTexture=null;
   RenderTexture.ReleaseTemporary(small);RenderTexture.ReleaseTemporary(target);
 }
 public static void Build()=>new MeadowStudio().Generate();
 void Generate(){
   R.InitState(2538);Directory.CreateDirectory("Frames");
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   if(!AssetDatabase.IsValidFolder("Assets/MeadowArt"))AssetDatabase.CreateFolder("Assets","MeadowArt");
   var shader=Shader.Find("Meadow/Alpine");
   if(!shader||!shader.isSupported)throw new System.Exception("Meadow shader unavailable");
   paint=Store(new Material(shader){name="Alpine daylight"},"Alpine");
   Hero();Field();Grove();Cliffs();Peaks();
   var sun=new GameObject("Late morning").AddComponent<Light>();
   sun.type=LightType.Directional;sun.transform.rotation=Quaternion.LookRotation(P(-1.15f,-1f,.33f));
   sun.color=Color.white;sun.intensity=1;sun.shadows=LightShadows.Soft;sun.shadowStrength=.95f;
   sun.shadowNormalBias=.16f;sun.shadowBias=.07f;RenderSettings.sun=sun;
   var cam=new GameObject("Main Camera").AddComponent<Camera>();
   cam.tag="MainCamera";cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.blue;
   cam.nearClipPlane=.055f;cam.farClipPlane=440;cam.allowHDR=false;cam.aspect=16f/9;
   cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;
   MainView(cam);
   const string scenePath="Assets/Scenes/Meadow.unity";
   if(!EditorSceneManager.SaveScene(scene,scenePath))throw new System.Exception("Could not save meadow");
   EditorBuildSettings.scenes=new[]{
      new EditorBuildSettingsScene(scenePath,true),
      new EditorBuildSettingsScene("Assets/Scenes/FirstKick.unity",true),
      new EditorBuildSettingsScene("Assets/Scenes/RopePass.unity",true)};
   AssetDatabase.SaveAssets();
   scene=EditorSceneManager.OpenScene(scenePath,OpenSceneMode.Single);
   cam=GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
   foreach(var mr in Object.FindObjectsByType<MeshRenderer>()){
     if(mr.sharedMaterial==null||mr.sharedMaterial.shader!=shader||!mr.GetComponent<MeshFilter>().sharedMesh)
        throw new System.Exception("Missing art on "+mr.gameObject.name);
   }
   Frame(cam,"01-Meadow");
   View(cam,P(1.53f,1.05f,2.34f),4.8f,228,34);
   Frame(cam,"02-Hero");
   View(cam,P(-3.91f,2.13f,-3.59f),8.6f,29,49);
   Frame(cam,"03-Trail");
   MainView(cam);
   foreach(var message in ShaderUtil.GetShaderMessages(shader)) Debug.Log("Alpine "+message.severity+" "+message.message);
   Debug.Log("MEADOW SAVED "+scene.path+" | "+SystemInfo.graphicsDeviceName+" | "+GraphicsSettings.currentRenderPipeline);
 }
}
