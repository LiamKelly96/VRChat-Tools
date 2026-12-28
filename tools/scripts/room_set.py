"""A ready-made room for a toggle: a cabin wall with a sliding window, a desk with a PC, and a rolling chair. Modelled with shapes.py.
  python3 room_set.py ../../my-toggle/unity/my [picture.jpg]       writes my_props.json and my_atlas.png, and a picture to check
Fits an avatar with its head about 1 m up, sitting at 0,0 and facing the viewer. Change the numbers for anyone else.
Parts: Wall, Sash (slides along x), Desk, Screen (switch it on by itself, with a glowing material), Chair (modelled round its own middle, seat 0.30 m up).
Places below are written in the picture's directions, so X() flips left and right. The web page and notice are made up."""
from shapes import *
im=palette(1024,dict(wall=(92,84,84),wall2=(74,68,70),frame=(140,142,158),blind=(126,128,146),metal=(150,154,160),dark=(44,44,48),pc=(112,106,102),pc2=(84,80,78),top=(196,196,200),brown=(104,48,30),yellow=(222,176,40),red=(168,28,36),white=(232,232,228),teal=(90,190,190),clear=(176,214,220),rubber=(28,28,30),key=(214,212,204),green=(90,220,120)))
# the page on the screen: a made-up search page
p=np.full((480,640,3),(250,246,240),'u1');cv2.rectangle(p,(0,0),(640,52),(196,150,96),-1);cv2.rectangle(p,(90,14),(560,40),(255,255,255),-1)
for i in range(3): cv2.circle(p,(20+i*22,27),7,(250,240,230),-1)
def tx(s,x,y,h,c,w=2): cv2.putText(p,s,(x,y),cv2.FONT_HERSHEY_DUPLEX,h,c,w,cv2.LINE_AA)
tx('www.findastuff.web',102,33,.55,(90,90,90),1);tx('FindaStuff',178,128,1.7,(170,60,150),3);cv2.rectangle(p,(110,152),(450,186),(150,150,150),2);tx('is the internet back?',122,176,.6,(60,60,60),1);cv2.rectangle(p,(462,150),(540,188),(60,170,240),-1);tx('GO',484,177,.75,(255,255,255))
for i in range(5):
    y=222+i*50;cv2.rectangle(p,(40,y),(100,y+36),[(200,190,120),(120,190,210),(170,150,220),(150,210,160),(210,170,150)][i],-1);cv2.rectangle(p,(116,y+2),(116+[330,270,360,300,240][i],y+12),(190,110,50),-1);cv2.rectangle(p,(116,y+20),(116+[440,410,470,380,430][i],y+26),(170,170,170),-1)
im[:480,:640]=p
n=np.full((160,130,3),(40,176,226),'u1');cv2.rectangle(n,(6,6),(123,153),(20,20,20),3);cv2.fillPoly(n,[np.array([(65,24),(108,96),(22,96)])],(20,20,20));cv2.rectangle(n,(61,46),(69,74),(40,176,226),-1);cv2.circle(n,(65,85),4,(40,176,226),-1)
for i in range(3): cv2.rectangle(n,(24,108+i*13),(106-14*i,114+i*13),(20,20,20),-1)
im[500:660,:130]=n;X=lambda q:-q
def bx(m,l,r,b,t,z0,z1,col,bev=.004): box(m,(X((l+r)/2),(b+t)/2,(z0+z1)/2),((r-l)/2,(t-b)/2,(z1-z0)/2),col,bev=bev)
# ---- the wall: the window is HL..HR across and SILL..HEAD up.
SILL,HEAD,HW,Z0,Z1=.38,1.32,.41,-.85,-.80;WL,WR,WT=-1.02,1.30,1.72
w=M()
bx(w,WL,-HW,0,WT,Z0,Z1,'wall');bx(w,HW,WR,0,WT,Z0,Z1,'wall');bx(w,-HW-.002,HW+.002,0,SILL-.012,Z0,Z1,'wall');bx(w,-HW-.002,HW+.002,HEAD+.012,WT,Z0,Z1,'wall')
for x in np.arange(WL+.10,WR,.155):                                     # upright ribs, like a site cabin
    if abs(x)>HW+.06: bx(w,x-.012,x+.012,.07,WT-.05,Z1,Z1+.010,'wall2',.003);bx(w,x-.012,x+.012,.07,WT-.05,Z0-.010,Z0,'wall2',.003)
bx(w,WL,WR,0,.065,Z1,Z1+.016,'wall2');bx(w,WL,WR,WT-.05,WT,Z1,Z1+.016,'wall2')
for a,b,c,d in((-HW-.045,HW+.045,HEAD,HEAD+.045),(-HW-.045,-HW,SILL,HEAD),(HW,HW+.045,SILL,HEAD)): bx(w,a,b,c,d,Z0-.014,Z1+.016,'frame')
bx(w,-HW-.065,HW+.065,SILL-.028,SILL,Z0-.022,Z1+.042,'frame',.008)       # the sill
for i in range(5): bx(w,-HW+.01,HW-.01,HEAD+.050+i*.020,HEAD+.066+i*.020,Z1+.012,Z1+.030,'blind',.003)
bx(w,-HW-.05,1.27,HEAD+.052,HEAD+.066,Z0-.040,Z0-.012,'metal',.003);bx(w,-HW-.05,1.27,SILL-.050,SILL-.036,Z0-.040,Z0-.012,'metal',.003)   # rails for the pane, outside
a=-.80;picture(w,[(X(a),1.18,Z1+.012),(X(a+.13),1.18,Z1+.012),(X(a+.13),1.34,Z1+.012),(X(a),1.34,Z1+.012)],0,500,130,660,(0,0,1))
bx(w,.70,1.10,.74,1.42,Z1+.012,Z1+.020,'red',.002);bx(w,.80,1.00,.98,1.22,Z1+.019,Z1+.023,'white',.001);bx(w,.84,.96,1.03,1.17,Z1+.022,Z1+.026,'red',.001);cyl(w,(X(.66),1.43,Z1+.018),(X(1.14),1.43,Z1+.018),.010,'metal')
# ---- the pane: slides to picture right along the outside
g=M();G0,G1=Z0-.036,Z0-.018
for a,b,c,d in((-HW-.02,-HW+.028,SILL-.03,HEAD+.05),(HW-.028,HW+.02,SILL-.03,HEAD+.05),(-HW,HW,SILL-.03,SILL+.022),(-HW,HW,HEAD,HEAD+.05),(-.012,.012,SILL,HEAD)): bx(g,a,b,c,d,G0,G1,'frame')
bx(g,-HW-.006,-HW+.014,.74,.84,G0-.012,G0,'dark',.003)
# ---- the desk and everything on it
d=M();T=.455;bx(d,-.70,.44,T-.022,T,.165,.62,'top',.006);bx(d,-.68,.42,T-.045,T-.020,.185,.60,'dark',.004)
for x in(-.64,.38):
    for z in(.205,.58): cyl(d,(X(x),0,z),(X(x),T-.03,z),.010,'dark',seg=10)
    cyl(d,(X(x),.10,.205),(X(x),.10,.58),.007,'dark',seg=8)
def yawed(c,deg): R=rot((0,1,0),deg);return lambda q:np.array(c)+R @ np.array(q,float),R
MC=(X(-.235),0,.43);ang=180+28;P,R=yawed(MC,ang)                         # the monitor faces whoever sits at 0, a little to picture left so that their face still shows
box(d,P((0,T+.008,0)),(.075,.008,.055),'pc2',R);box(d,P((0,T+.055,-.012)),(.022,.050,.012),'pc2',R)
C=P((0,T+.205,0));box(d,C,(.165,.128,.016),'pc',R,bev=.008);box(d,P((0,T+.205,-.026)),(.115,.090,.014),'pc',R,bev=.008);box(d,P((0,T+.20,-.040)),(.050,.045,.006),'pc2',R,bev=.004)
for i in range(6): box(d,P((.070+i*.007,T+.135,-.041)),(.002,.014,.002),'dark',R,bev=.0005)
box(d,P((0,T+.205,.0155)),(.146,.110,.002),'dark',R,bev=.001)
s=M();q=[P((x,T+.205+y,.0185)) for x,y in((.142,-.106),(-.142,-.106),(-.142,.106),(.142,.106))];picture(s,q,0,0,640,480,R @ np.array([0,0,1.]))
P2,R2=yawed((X(-.575),0,.40),180);box(d,P2((0,T+.165,0)),(.062,.163,.150),'pc',R2,bev=.008)
for y in(.265,.225): box(d,P2((0,T+y,.151)),(.050,.014,.002),'pc2',R2,bev=.001)
box(d,P2((.02,T+.13,.151)),(.010,.010,.003),'green',R2,bev=.002)
for i in range(7): box(d,P2((0,T+.05+i*.022,-.151)),(.044,.005,.002),'dark',R2,bev=.001)
KB=(X(.045),0,.255);P3,R3=yawed(KB,180+6);box(d,P3((0,T+.007,0)),(.130,.007,.046),'key',R3,bev=.004)
for r in range(4):
    for c in range(12): box(d,P3((-.110+c*.020,T+.0155,-.030+r*.020)),(.0085,.0025,.0082),'white',R3,bev=.0015)
MS=(X(-.150),0,.262);box(d,(MS[0],T+.002,MS[2]),(.060,.002,.060),'dark',bev=.001);turn(d,(MS[0],T+.004,MS[2]),(0,1,0),[(0,.020),(.007,.020),(.013,.014),(.016,.005),(.0165,0)],'key',16,(1,1.45))
for x,z in((.30,.40),(.375,.44)): turn(d,(X(x),T,z),(0,1,0),[(0,0),(0,.028),(0,.028),(.085,.028),(.110,.012),(.110,.012),(.128,.012),(.128,.012),(.128,0)],'clear',14);turn(d,(X(x),T+.030,z),(0,1,0),[(0,.0286),(.036,.0286)],'teal',14)
cyl(d,(X(-.60),T+.02,.545),(X(-.60),.02,.60),.004,'rubber',seg=8)
# ---- the chair: the seat is 0.30 off the floor
h=M();box(h,(0,.278,0),(.135,.022,.130),'brown',bev=.012);box(h,(0,.53,-.150),(.120,.115,.016),'brown',bev=.012);box(h,(0,.35,-.150),(.014,.10,.007),'dark',bev=.003);box(h,(0,.254,-.075),(.014,.006,.080),'dark',bev=.003);cyl(h,(0,.07,0),(0,.256,0),.014,'metal')
for i in range(5):
    a=np.radians(72*i+90);v=np.array([np.cos(a),0,np.sin(a)]);cyl(h,(0,.075,0),v*.145+[0,.050,0],.012,'dark',r2=.008,seg=8);c=v*.145+[0,.020,0];n=np.array([-v[2],0,v[0]]);cyl(h,c-n*.012,c+n*.012,.020,'rubber',seg=14)
parts=dict(Wall=w,Sash=g,Desk=d,Screen=s,Chair=h)
if __name__=='__main__':
    if len(sys.argv)<2: raise SystemExit(__doc__)
    save(sys.argv[1],parts)
    if len(sys.argv)>2:
        from render import view
        its=items(parts,dict(Sash=(-.5,0,0),Chair=(-.44,0,-.20)));cv2.imwrite(sys.argv[2],np.hstack([view(its,(-.1,1.1,3.4),(-.1,.75,-.2),36),view(its,(1.6,1.5,.6),(0,.6,-.2),50),view(its,(0,.95,-.35),(.05,.55,.4),60)]))
