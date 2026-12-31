// Sculpts a ring of cumulus clouds around you, and a low grey deck for bad weather, then works out how much light gets into them from above, from the left and from the right.
// g++ -O3 -march=native -ffast-math -fopenmp clouds.cpp -o clouds ; ./clouds fair 4096 1024 out.rgba ; ./clouds deck 2048 512 out.rgba       (clouds.py runs it and saves the pictures)
// Each pixel: red = lit from above, green = from the right, blue = from the left, alpha = how solid it is. Across is the compass, up is height above the horizon, 0 to .75 radians.
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <cmath>
#include <vector>
#include <random>
#include <algorithm>
using namespace std; typedef float F; struct V{F x,y,z;}; static V operator+(V a,V b){return{a.x+b.x,a.y+b.y,a.z+b.z};} static V operator*(V a,F k){return{a.x*k,a.y*k,a.z*k};} static V operator-(V a,V b){return{a.x-b.x,a.y-b.y,a.z-b.z};} static F dot(V a,V b){return a.x*b.x+a.y*b.y+a.z*b.z;} static F len(V a){return sqrtf(dot(a,a));}
static F sat(F x){return x<0?0:x>1?1:x;} static F ss(F a,F b,F x){x=sat((x-a)/(b-a));return x*x*(3-2*x);}
const int N=96; static vector<F> vol; // tiling puffs: rounded cells, three sizes on top of each other
static void noise(){vol.resize(N*N*N);mt19937 r(7);uniform_real_distribution<F> u(0,1);vector<F> out(N*N*N,0);F w=1,tot=0;for(int f:{4,8,16}){vector<V> p(f*f*f);for(auto&q:p)q={u(r),u(r),u(r)};
 #pragma omp parallel for
 for(int z=0;z<N;z++)for(int y=0;y<N;y++)for(int x=0;x<N;x++){F X=x*f/(F)N,Y=y*f/(F)N,Z=z*f/(F)N,b=9;int i=X,j=Y,k=Z;for(int a=-1;a<2;a++)for(int c=-1;c<2;c++)for(int d=-1;d<2;d++){int A=(i+a+f)%f,C=(j+c+f)%f,D=(k+d+f)%f;V q=p[(D*f+C)*f+A];F dx=i+a+q.x-X,dy=j+c+q.y-Y,dz=k+d+q.z-Z;b=min(b,dx*dx+dy*dy+dz*dz);}out[(z*N+y)*N+x]+=w*(1-min(1.f,sqrtf(b)*1.05f));}tot+=w;w*=.52f;}for(auto&q:out)q/=tot;vol.swap(out);}
static F puff(V p){F x=p.x*N,y=p.y*N,z=p.z*N;int i=floorf(x),j=floorf(y),k=floorf(z);F a=x-i,b=y-j,c=z-k;auto g=[&](int A,int B,int C){return vol[((((C%N)+N)%N)*N+(((B%N)+N)%N))*N+(((A%N)+N)%N)];};auto L=[](F u,F v,F t){return u+(v-u)*t;};return L(L(L(g(i,j,k),g(i+1,j,k),a),L(g(i,j+1,k),g(i+1,j+1,k),a),b),L(L(g(i,j,k+1),g(i+1,j,k+1),a),L(g(i,j+1,k+1),g(i+1,j+1,k+1),a),b),c);}
struct Ball{V c;F r;};struct Cloud{V c;F r,base,big;vector<Ball> b;};static vector<Cloud> all;static bool deck;
static void place(int seed){mt19937 r(seed);uniform_real_distribution<F> u(0,1);auto R=[&](F a,F b){return a+u(r)*(b-a);};
 auto add=[&](F az,F far,F size,F tall){Cloud c;c.base=R(.92f,1.12f);c.big=size;V m={sinf(az)*far,c.base,cosf(az)*far};F along=R(0,6.28f);V d={cosf(along),0,sinf(along)};int n=10+size*13;for(int i=0;i<n;i++){F t=R(-1,1),s=R(-.55f,.55f);F dome=1-t*t*.85f;F q=size*R(.22f,.42f)*(.55f+.45f*dome);V p=m+d*(t*size)+V{-d.z,0,d.x}*(s*size*dome);p.y=c.base+q*.35f+R(0,1)*R(.2f,1)*size*tall*dome;c.b.push_back({p,q});}c.c=m;c.c.y+=size*tall*.4f;c.r=0;for(auto&b:c.b)c.r=max(c.r,len(b.c-c.c)+b.r*1.5f);all.push_back(c);};
 auto gap=[&](F az){return sinf(az*2+.6f)*.5f+sinf(az*3+2.1f)*.5f+R(-.35f,.35f)<-.12f;}; // bunched up in places, with open sky between
 for(int i=0;i<9;i++)if(!gap(i*.698f))add(i*.698f+R(-.25f,.25f),R(3.6f,5.6f),R(.6f,1.05f),R(.4f,.7f)); // a few close ones, up high
 for(int i=0;i<18;i++)if(!gap(i*.349f+.3f))add(i*.349f+R(-.16f,.16f),R(7,12),R(1.f,2.3f),R(.45f,.9f)); // the big banks
 for(int i=0;i<44;i++)if(!gap(i*.1428f+.5f)||i%3==0)add(i*.1428f+R(-.07f,.07f),R(15,30),R(1.1f,2.7f),R(.45f,.95f));} // small and crowded, down by the horizon
static F field(V p,const vector<int>&near_){ // negative inside
 if(deck){F q=puff({p.x*.17f,.3f,p.z*.13f})*.75f+puff({p.x*.047f+.4f,.7f,p.z*.047f})*.65f;F top=1.02f+q*1.1f,low=1.10f-q*.75f;F d=max(p.y-top,low-p.y);return d+(.36f-puff({p.x*.32f,p.y*.42f,p.z*.32f}))*.22f;}
 F d=1e9;for(int i:near_){const Cloud&c=all[i];{F q=len(p-c.c)-c.r;if(q>.35f){d=min(d,q);continue;}}F e=1e9;for(auto&b:c.b){F q=len(p-b.c)-b.r;F k=b.r*.32f,h=sat(.5f+.5f*(q-e)/k);e=e>1e8f?q:q+(e-q)*h-k*h*(1-h);}
  F s=.30f+.12f*c.big;F f=.62f/s*.34f;V o={p.x*f,p.y*f,p.z*f};F n=puff(o)*.72f+puff({o.x*2.7f+.31f,o.y*2.7f,o.z*2.7f+.17f})*.28f;e+=(.40f-n)*s*1.35f;F fl=c.base+.05f*sinf(p.x*3+p.z*2)-p.y+(.35f-n)*.10f;F k=.10f,h=sat(.5f+.5f*(fl-e)/k);e=e+(fl-e)*h+k*h*(1-h);d=min(d,e);}return d;}
int main(int ac,char**av){deck=!strcmp(av[1],"deck");int W=atoi(av[2]),H=atoi(av[3]);noise();place(ac>5?atoi(av[5]):11);vector<unsigned char> out(W*H*4);
 #pragma omp parallel for schedule(dynamic,2)
 for(int j=0;j<H;j++)for(int i=0;i<W;i++){F acc[4]={0},Lr=0,Lt=0,Ll=0,al=0;const int S=2;for(int sy=0;sy<S;sy++){F az=(i+.25f+.5f*sy)/W*6.2831853f,el=(1-(j+.25f+.5f*((sy+0)&1))/H)*.75f;V d={sinf(az)*cosf(el),sinf(el),cosf(az)*cosf(el)},rt={cosf(az),0,-sinf(az)};
   vector<int> near_;F t0=1e9,t1=0;if(deck){if(d.y<.03f)d.y=.03f;t0=.6f/d.y;t1=min(70.f,2.1f/d.y);}else for(int k=0;k<(int)all.size();k++){F b=dot(all[k].c,d),c=dot(all[k].c,all[k].c)-b*b,r=all[k].r+.3f;if(c<r*r&&b>0){F h=sqrtf(r*r-c);near_.push_back(k);t0=min(t0,b-h);t1=max(t1,b+h);}}
   F T=1,t=max(t0,.5f),lt=0,lr=0,ll=0;for(int n=0;n<420&&t<t1&&T>.015f;n++){V p=d*t;F f=field(p,near_);F fine=deck?.055f:.028f+t*.0011f;if(f>.0f){t+=max(f*.6f,fine);continue;}
     F den=sat(-f/(.05f+t*.004f))*(deck?5.f:9.f);F a=1-expf(-den*fine);auto in=[&](V l){F tau=0,st=.045f+t*.0006f,q=st*.7f;for(int m=0;m<8;m++){F g=field(p+l*q,near_);tau+=sat(-g/(.05f+t*.004f))*st*(deck?3.2f:5.5f);st*=1.55f;q+=st;}return .60f*expf(-tau)+.28f*expf(-tau*.30f)+.12f*expf(-tau*.08f);};
     F u=in({rt.x*.12f,.99f,rt.z*.12f}),r=in({rt.x*.90f,.43f,rt.z*.90f}),l=in({-rt.x*.90f,.43f,-rt.z*.90f});lt+=T*a*u;lr+=T*a*r;ll+=T*a*l;T*=1-a;t+=fine;}
   F A=1-T;al+=A;Lt+=lt;Lr+=lr;Ll+=ll;}
  F k=al>1e-4f?1/al:0;unsigned char*o=&out[(j*W+i)*4];o[0]=sat(Lt*k)*255+.5f;o[1]=sat(Lr*k)*255+.5f;o[2]=sat(Ll*k)*255+.5f;o[3]=sat(al/S)*255+.5f;}
 FILE*f=fopen(av[4],"wb");fwrite(out.data(),1,out.size(),f);fclose(f);}
