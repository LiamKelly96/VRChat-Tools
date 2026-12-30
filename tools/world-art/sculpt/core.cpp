#include <vector>
#include <queue>
#include <cmath>
#include <cstring>
#include <algorithm>
#include <set>
using namespace std; typedef double D;
struct Q{D m[10];Q(){memset(m,0,80);}void add(const Q&o){for(int i=0;i<10;i++)m[i]+=o.m[i];}};
static D err(const Q&q,const D*v){const D*m=q.m;D x=v[0],y=v[1],z=v[2];return m[0]*x*x+2*m[1]*x*y+2*m[2]*x*z+2*m[3]*x+m[4]*y*y+2*m[5]*y*z+2*m[6]*y+m[7]*z*z+2*m[8]*z+m[9];}
struct E_{D c;int a,b,va,vb;D p[3];bool operator<(const E_&o)const{return c>o.c;}};
extern "C" int simplify(D*V,int nv,int*F,int nf,int target,const D*imp){
 vector<Q> q(nv);vector<int> ver(nv,0);vector<char> dead(nv,0),fd(nf,0);vector<vector<int>> vf(nv);
 auto nrm=[&](int f,D*n){D*a=V+3*F[3*f],*b=V+3*F[3*f+1],*c=V+3*F[3*f+2];D u[3],w[3];for(int i=0;i<3;i++){u[i]=b[i]-a[i];w[i]=c[i]-a[i];}n[0]=u[1]*w[2]-u[2]*w[1];n[1]=u[2]*w[0]-u[0]*w[2];n[2]=u[0]*w[1]-u[1]*w[0];return sqrt(n[0]*n[0]+n[1]*n[1]+n[2]*n[2]);};
 for(int f=0;f<nf;f++){D n[3];D l=nrm(f,n);if(l<1e-30)l=1e-30;for(int i=0;i<3;i++)n[i]/=l;D*a=V+3*F[3*f];D d=-(n[0]*a[0]+n[1]*a[1]+n[2]*a[2]);Q k;D pl[4]={n[0],n[1],n[2],d};int t=0;for(int i=0;i<4;i++)for(int j=i;j<4;j++)k.m[t++]=pl[i]*pl[j]*l;for(int i=0;i<3;i++){Q kk=k;for(int j=0;j<10;j++)kk.m[j]*=imp[F[3*f+i]];q[F[3*f+i]].add(kk);vf[F[3*f+i]].push_back(f);}}
 priority_queue<E_> h;
 auto push=[&](int a,int b){Q s=q[a];s.add(q[b]);E_ e;e.a=a;e.b=b;e.va=ver[a];e.vb=ver[b];D*m=s.m;D A[3][4]={{m[0],m[1],m[2],-m[3]},{m[1],m[4],m[5],-m[6]},{m[2],m[5],m[7],-m[8]}};D det=A[0][0]*(A[1][1]*A[2][2]-A[1][2]*A[2][1])-A[0][1]*(A[1][0]*A[2][2]-A[1][2]*A[2][0])+A[0][2]*(A[1][0]*A[2][1]-A[1][1]*A[2][0]);D best=1e300;D len=0;for(int i=0;i<3;i++){D d=V[3*a+i]-V[3*b+i];len+=d*d;}
  auto tr=[&](D*p){D c=err(s,p);if(c<best){best=c;memcpy(e.p,p,24);}};
  D tz=(m[0]+m[4]+m[7])/3;if(fabs(det)>1e-4*tz*tz*tz){D p[3];for(int c=0;c<3;c++){D B[3][3];for(int i=0;i<3;i++)for(int j=0;j<3;j++)B[i][j]=j==c?A[i][3]:A[i][j];p[c]=(B[0][0]*(B[1][1]*B[2][2]-B[1][2]*B[2][1])-B[0][1]*(B[1][0]*B[2][2]-B[1][2]*B[2][0])+B[0][2]*(B[1][0]*B[2][1]-B[1][1]*B[2][0]))/det;}D dd=0;for(int i=0;i<3;i++){D d=p[i]-(V[3*a+i]+V[3*b+i])/2;dd+=d*d;}if(dd<len*2)tr(p);}
  D mid[3];for(int i=0;i<3;i++)mid[i]=(V[3*a+i]+V[3*b+i])/2;tr(mid);tr(V+3*a);tr(V+3*b);e.c=max(best,0.0)+len*tz*1e-4;h.push(e);};
 for(int f=0;f<nf;f++)for(int i=0;i<3;i++){int a=F[3*f+i],b=F[3*f+(i+1)%3];if(a<b)push(a,b);}
 int left=nf;
 while(left>target&&!h.empty()){E_ e=h.top();h.pop();int a=e.a,b=e.b;if(dead[a]||dead[b]||ver[a]!=e.va||ver[b]!=e.vb)continue;
  set<int> na,nb;for(int f:vf[a])if(!fd[f])for(int i=0;i<3;i++)na.insert(F[3*f+i]);for(int f:vf[b])if(!fd[f])for(int i=0;i<3;i++)nb.insert(F[3*f+i]);int sh=0;for(int x:na)if(x!=a&&x!=b&&nb.count(x))sh++;if(sh>2)continue;
  bool ok=true;for(int s=0;s<2&&ok;s++){int v=s?b:a,o=s?a:b;for(int f:vf[v]){if(fd[f])continue;bool has=false;for(int i=0;i<3;i++)if(F[3*f+i]==o)has=true;if(has)continue;D n0[3],n1[3];D l0=nrm(f,n0);D sv[3];memcpy(sv,V+3*v,24);memcpy(V+3*v,e.p,24);D l1=nrm(f,n1);memcpy(V+3*v,sv,24);if(l1<1e-14||(n0[0]*n1[0]+n0[1]*n1[1]+n0[2]*n1[2])<0.25*l0*l1){ok=false;break;}}}
  if(!ok)continue;memcpy(V+3*a,e.p,24);q[a].add(q[b]);dead[b]=1;ver[a]++;
  for(int f:vf[b]){if(fd[f])continue;bool has=false;for(int i=0;i<3;i++)if(F[3*f+i]==a)has=true;if(has){fd[f]=1;left--;}else{for(int i=0;i<3;i++)if(F[3*f+i]==b)F[3*f+i]=a;vf[a].push_back(f);}}
  vector<int> keep;set<int> nn;for(int f:vf[a])if(!fd[f]){keep.push_back(f);for(int i=0;i<3;i++)if(F[3*f+i]!=a)nn.insert(F[3*f+i]);}vf[a]=keep;for(int x:nn)push(a,x);}
 int k=0;for(int f=0;f<nf;f++)if(!fd[f]){for(int i=0;i<3;i++)F[3*k+i]=F[3*f+i];k++;}return k;}
// raster triangles in uv: writes tri id +1 and barycentrics
extern "C" void rast(const float*uv,const int*F,int nf,int W,int H,int*id,float*bc){
 for(int f=0;f<nf;f++){const float*a=uv+2*F[3*f],*b=uv+2*F[3*f+1],*c=uv+2*F[3*f+2];float ax=a[0]*W,ay=a[1]*H,bx=b[0]*W,by=b[1]*H,cx=c[0]*W,cy=c[1]*H;float d=(bx-ax)*(cy-ay)-(cx-ax)*(by-ay);if(fabs(d)<1e-9)continue;int x0=max(0,(int)floor(min(ax,min(bx,cx))-1)),x1=min(W-1,(int)ceil(max(ax,max(bx,cx))+1)),y0=max(0,(int)floor(min(ay,min(by,cy))-1)),y1=min(H-1,(int)ceil(max(ay,max(by,cy))+1));
  for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){float px=x+.5f,py=y+.5f;float v=((px-ax)*(cy-ay)-(cx-ax)*(py-ay))/d,w=((bx-ax)*(py-ay)-(px-ax)*(by-ay))/d,u=1-v-w;float m=min(u,min(v,w));if(m<-1e-4f)continue;int i=y*W+x;id[i]=f+1;bc[2*i]=v;bc[2*i+1]=w;}}}
// z-buffered view: P is nv*3 screen x,y,depth
extern "C" void view(const float*P,const int*F,int nf,int W,int H,int*id,float*bc,float*z){
 for(int f=0;f<nf;f++){const float*a=P+3*F[3*f],*b=P+3*F[3*f+1],*c=P+3*F[3*f+2];float d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1]);if(d<=1e-9)continue;int x0=max(0,(int)floor(min(a[0],min(b[0],c[0])))),x1=min(W-1,(int)ceil(max(a[0],max(b[0],c[0])))),y0=max(0,(int)floor(min(a[1],min(b[1],c[1])))),y1=min(H-1,(int)ceil(max(a[1],max(b[1],c[1]))));
  for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){float px=x+.5f,py=y+.5f;float v=((px-a[0])*(c[1]-a[1])-(c[0]-a[0])*(py-a[1]))/d,w=((b[0]-a[0])*(py-a[1])-(px-a[0])*(b[1]-a[1]))/d,u=1-v-w;if(u<0||v<0||w<0)continue;float q=u*a[2]+v*b[2]+w*c[2];int i=y*W+x;if(q<z[i]){z[i]=q;id[i]=f+1;bc[2*i]=v;bc[2*i+1]=w;}}}}
