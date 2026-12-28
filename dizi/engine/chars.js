// KAT KARŞILIĞI oyuncu kadrosu. Yerel uzay: ayak orta noktası (0,0), yukarı eksi; +x karakterin baktığı yön (flip ile aynalanır)
let TX={};
function initTex(){const pc=mk(8,8).getContext('2d'),pat=(c,s=1)=>{const p=pc.createPattern(c,'repeat');p.setTransform(new DOMMatrix().scale(s));return p};
  TX.weave=pat(texc(128,128,(x,y)=>{const v=235-((x>>1)+(y>>1)&1)*46-H2(x,y)*40;return[v,v,v]}),.55);
  TX.knit=pat(texc(120,120,(x,y)=>{const u=x%12-6,w=(y+abs(u)*.9)%10;const v=(w<3?150:235)-(abs(u)>4.6?50:0)-H2(x,y)*24;return[v,v,v]}),.62);
  TX.argyle=pat(texc(120,160,(x,y)=>{const d=abs(x-60)/60+abs(y-80)/80,l=abs(((x/60+y/80)%1))<.03||abs(((x/60-y/80+4)%1))<.03;const u=x%8-4,k=((y+abs(u))%7<2?205:255);const m=d<.98?[200,130,110]:[255,255,255];return l?[240,205,150]:m.map(v=>v*k/255)}),.5);
  TX.plaid=pat(texc(96,96,(x,y)=>{let v=[222,214,205];const a=x%48,b=y%48;if(a<20)v=v.map((q,i)=>q*[.78,.42,.40][i]);if(b<20)v=v.map((q,i)=>q*[.80,.50,.48][i]);if(abs(a-34)<1.5||abs(b-34)<1.5)v=[60,60,90];const n=1-H2(x,y)*.14;return v.map(q=>q*n)}),.75);
  TX.flor=pat(texc(160,160,(x,y)=>{for(let i=0;i<9;i++){const cx=(i*61)%160,cy=(i*97)%160,dx=((x-cx+240)%160)-80,dy=((y-cy+240)%160)-80,r=hypot(dx,dy),a=atan2(dy,dx);if(r<4)return[250,210,80];if(r<11+4*cos(5*a+i))return i%3?[225,70,100]:[250,240,235];if(r<17&&sin(3*a+i)>.8)return[70,130,80]}return[90,60,120]}),.7);
}
// ---------- EL ----------
const HP={relax:[[.25,.5],[.32,.6],[.4,.65],[.5,.7],[-.7,.3]],open:[[-.32,.05],[-.1,.04],[.12,.05],[.36,.1],[-1.05,-.1]],point:[[-.05,0],[.55,2.2],[.65,2.3],[.75,2.3],[-.2,1.3]],grip:[[.35,1.9],[.4,2],[.45,2],[.5,2],[-.1,1.2]],flat:[[-.08,.05],[0,.05],[.08,.05],[.16,.06],[-.5,.1]]};
function hand(c,x,y,a,pose,skin,s=1,mir=1){c.save();c.translate(x,y);c.rotate(a);c.scale(s,s*mir);const P=HP[pose]||HP.relax,L=[25,28,26,20,19],Y=[-10.5,-3.7,3.4,10,-11],W=[5.4,5.6,5.3,4.6,5.8];
  const fing=i=>{const[b,k]=P[i],o=i==4?[9,Y[4]]:[31,Y[i]*1.05],l=L[i],p1=[o[0]+cos(b)*l*.52,o[1]+sin(b)*l*.52],p2=[p1[0]+cos(b+k)*l*.5,p1[1]+sin(b+k)*l*.5];const w=W[i];
    line(c,[o,p1,p2],w*2+2.4,dk(skin,.62));line(c,[o,p1,p2],w*2,skin);line(c,[[o[0],o[1]-w*.35],[p1[0],p1[1]-w*.35],[p2[0],p2[1]-w*.35]],w*.75,lt(skin,.35),.6);
    line(c,[[p1[0]-1,p1[1]-w*.6],[p1[0]+1,p1[1]+w*.6]],1,dk(skin,.55),.45);if(pose!='grip'&&!(pose=='point'&&i>0)){c.fillStyle=rgb(lt(skin,.5),.75);c.fill(el(p2[0]+cos(b+k)*1.5,p2[1]+sin(b+k)*1.5-1,3.3,2.5,b+k))}};
  [3,2,1,0].forEach(fing);vol(c,blob([[-4,-10],[12,-15],[30,-15],[36,-4],[35,10],[26,15],[8,13],[-4,10]]),skin,{b:[-4,-15,36,15],k:5});line(c,[[8,-5],[18,-1],[27,-4]],1.1,dk(skin,.5),.35);fing(4);c.restore()}
// ---------- YÜZ ----------
function eye(c,x,y,sx,S,D,side){const w=17.5*sx,op=clamp(S.eo*(1-S.blink),0,1.45),h=12.5*op,lo=5.8*(1-S.sq*.75)*min(1,op+.25),sk=D.skin;c.save();c.translate(x,y);
  glow(c,0,1,27,dk(sk,.5),.30,21);
  if(h>1.2){const p=new Path2D;p.moveTo(-w,2);p.bezierCurveTo(-w*.6,-h*1.25,w*.5,-h*1.3,w,0);p.bezierCurveTo(w*.6,lo*1.35,-w*.5,lo*1.5,-w,2);p.closePath();c.save();c.clip(p);
    const g=c.createLinearGradient(0,-h,0,lo);g.addColorStop(0,'#c9bfc0');g.addColorStop(.45,'#fbf6ef');g.addColorStop(1,'#e8dcd6');c.fillStyle=g;c.fillRect(-w,-20,2*w,40);
    const ix=S.gx*8.5*sx,iy=S.gy*5-1.5,r=9.2;c.save();c.translate(ix,iy);c.scale(.62+.38*sx,1);const q=c.createRadialGradient(0,1.5,1,0,0,r);q.addColorStop(0,rgb(lt(D.iris,.35)));q.addColorStop(.65,rgb(hex(D.iris)));q.addColorStop(1,rgb(dk(D.iris,.75)));c.fillStyle=q;c.fill(el(0,0,r,r));
    for(let i=0;i<18;i++){const a=i/18*TAU;line(c,[[cos(a)*4.2,sin(a)*4.2],[cos(a)*8,sin(a)*8]],.6,lt(D.iris,.5),.4)}c.fillStyle='#120b10';c.fill(el(0,0,4.1,4.1));c.fillStyle='rgba(255,255,255,.95)';c.fill(el(-3,-3.6,2.6,2.3));c.fillStyle='rgba(255,255,255,.45)';c.fill(el(3,3.2,1.5,1.3));c.restore();
    const u=c.createLinearGradient(0,-h,0,-h+9);u.addColorStop(0,'rgba(50,25,45,.55)');u.addColorStop(1,'rgba(50,25,45,0)');c.fillStyle=u;c.fillRect(-w,-20,2*w,40);c.restore();
    line(c,(()=>{const q=new Path2D;q.moveTo(-w,2);q.bezierCurveTo(-w*.6,-h*1.25,w*.5,-h*1.3,w,0);return q})(),D.lash?3.6:2.8,'#2a1a1e');if(D.lash)for(let i=0;i<4;i++){const u=.55+i*.13;line(c,[[lerp(-w,w,u),-h*.9*(1-(u-.45)**2*2.2)],[lerp(-w,w,u)+3+i,-h*.9*(1-(u-.45)**2*2.2)-5]],1.5,'#2a1a1e')}
    line(c,[[-w*.8,4.5],[0,lo+2.5],[w*.85,2.5]],1.2,dk(sk,.6),.55);line(c,[[-w*.85,-h*.75-2],[0,-h-5.5],[w*.9,-h*.7-2]],1.5,dk(sk,.6),.55)}
  else{line(c,[[-w,1],[0,6],[w,0]],3,'#2a1a1e');line(c,[[-w*.8,-6],[0,-8],[w*.8,-6]],1.4,dk(sk,.55),.45)}
  const bag=D.age*.55;if(bag){line(c,[[-w*.7,12],[0,16.5],[w*.75,11]],1.6,dk(sk,.5),bag*.8);line(c,[[w*side*.95+2*side,2],[w*side+10*side,-2]],1.1,dk(sk,.5),bag);line(c,[[w*side*.95+2*side,5],[w*side+10*side,8]],1.1,dk(sk,.5),bag)}
  c.restore()}
function brow(c,x,y,sx,S,D,side){const w=23*sx,r=S.br*11,a=S.ba*9;const R=rng(5+side),I=-side; // iç uç: burun tarafı
  for(let i=0;i<D.browN;i++){const u=R(),k=u*2-1,arch=-7*(1-k*k),inn=(k*I+1)/2;const px=x+k*w,py=y-r+arch+a*(inn-.35)*1.6+(R()-.5)*D.browT*(1-abs(k)*.45);line(c,[[px,py],[px+side*(5+R()*4),py-2+R()*3+abs(k)*2]],1.5+R(),mixc(D.browC,'#ffffff',R()*.12),.85)}}
function mouth(c,x,y,S,D){const o=S.m[0],wd=S.m[1],te=S.m[2],tg=S.m[3],sm=S.sm,W=(23+wd*7.5+max(0,sm)*7)*D.mw,H=o*25,cy=-sm*7.5,lip=D.lip,sk=D.skin;c.save();c.translate(x,y);
  const up=H*.26,dn=H*.86;
  if(o>.05){const p=new Path2D;p.moveTo(-W,cy);p.bezierCurveTo(-W*.55,-up*1.3-1+cy*.1,W*.55,-up*1.3-1+cy*.1,W,cy);p.bezierCurveTo(W*.7,dn*1.35,-W*.7,dn*1.35,-W,cy);p.closePath();
    line(c,p,8.5,lip);line(c,[[-W*.55,dn+3.5],[0,dn+6],[W*.55,dn+3.5]],2.2,lt(lip,.55),.55);c.fillStyle='#3a0f18';c.fill(p);c.save();c.clip(p);glow(c,0,dn*.4,W,'#160308',.8,dn+4);
    c.fillStyle=rgb(mixc('#c4555c','#e8898a',.3));c.fill(el(0,dn+ (tg?1:6),W*.6,H*.42+3));c.fillStyle='#f6efe4';const th=4+te*4;c.beginPath();c.roundRect(-W*.74,-up-7+cy*.3,W*1.48,th+6,4);c.fill();for(let i=-3;i<4;i++)line(c,[[i*W*.21,-up-4],[i*W*.21,-up+th-2]],.8,'#b9a99c',.6);if(te>.6&&o<.45){c.beginPath();c.roundRect(-W*.6,dn-4,W*1.2,8,3);c.fill()}c.restore();line(c,p,1.3,dk(lip,.7),.7)}
  else{line(c,[[-W*.7,cy*.6-1.5],[-6,-3.2],[0,-1.8],[6,-3.2],[W*.7,cy*.6-1.5]],5,lip,.75);line(c,[[-W*.55,cy*.35+4],[0,6],[W*.55,cy*.35+4]],6,lip,.8);line(c,[[-W*.4,5.5],[0,7.4],[W*.4,5.5]],2,lt(lip,.6),.5);line(c,[[-W,cy],[-W*.45,1.4],[0,.6],[W*.45,1.4],[W,cy]],2.2,dk(lip,.85),.9)}
  for(const s of[-1,1])line(c,[[s*W,cy-2],[s*(W+4),cy+2-sm*3]],1.8,dk(sk,.6),.5);line(c,[[-9,dn+15],[0,dn+17],[9,dn+15]],3,dk(sk,.5),.22);c.restore()}
function hairStrands(c,P,n,seed,col,col2,w=1.6){const R=rng(seed);for(let i=0;i<n;i++){const q=P(R(),R());line(c,q,w*(.6+R()*.9),mixc(col,col2,R()**2),.5+R()*.4)}}
function head(c,D,S){const y=S.yaw,o=S.m[0],F=D.face,sk=D.skin,w=F.w,ch=F.c+o*8,X=v=>v*(1-.10*abs(y))+y*25;c.save();
  D.hairBack&&D.hairBack(c,S,y);
  const ear=(s)=>{const ex=s<0?-w-1+max(0,y)*24+min(0,y)*8:w+1+min(0,y)*24+max(0,y)*8;vol(c,blob([[ex-s*4,-20],[ex+s*11,-24],[ex+s*15,-6],[ex+s*8,14],[ex-s*3,20]]),mixc(sk,'#d8705a',.18),{b:[ex-16,-24,ex+16,20],k:5});line(c,[[ex+s*2,-13],[ex+s*8,-12],[ex+s*8,-1],[ex+s*2,8]],2,dk(sk,.6),.45)};
  if(y<.35)ear(1);if(y>-.35)ear(-1);
  const pt=(a,b)=>[a+y*(b>0?13*b/100:3),b],f=blob([pt(0,-106),pt(46,-95),pt(w-2,-52),pt(w+(y>0?2:0),-10),pt(w-5,28),pt(F.j,64),pt(26,ch-2),pt(0,ch+3),pt(-26,ch-2),pt(-F.j,64),pt(-w+5,28),pt(-w,-10),pt(-w+2,-52),pt(-46,-95)]);
  vol(c,f,sk,{b:[-w,-106,w,ch],k:15,sa:.5,in:k=>{
    glow(k,X(-45),26,30,'#e0604e',.30*D.blush,24);glow(k,X(45),26,30,'#e0604e',.30*D.blush,24);glow(k,X(-16),-66,46,'#fff2d2',.32,30);glow(k,X(0),ch-10,26,lt(sk,.4),.3,16);
    if(D.beard){k.save();k.globalAlpha=D.beard;const R=rng(9);for(let i=0;i<620;i++){const a=(R()-.5)*2,b=R(),px=a*w,py=28+b*72;if(hypot(px-X(0),py-54)<22&&py<62&&abs(px-X(0))<18)continue;if(py<46&&abs(a)<.62&&!(py>36&&abs(px-X(0))<30))continue;k.fillStyle='rgba(40,35,45,.55)';k.fillRect(px+y*8,py,1.6,2)}k.restore();glow(k,X(0),76,62,'#3c3a4c',.30,36)}
    const ag=D.age;if(ag){for(let i=0;i<3;i++)line(k,[[X(-40+i*4),-66+i*11-S.br*4],[X(0),-70+i*11-S.br*7],[X(40-i*4),-66+i*11-S.br*4]],1.6,dk(sk,.5),ag*(.28+max(0,S.br)*.4))}
    if(S.ba>.2)for(const s of[-1,1])line(k,[[X(s*5),-30],[X(s*6),-44]],2.2,dk(sk,.6),S.ba*.6);
    for(const s of[-1,1])line(k,[[X(s*19),30],[X(s*(31+S.sm*4)),45],[X(s*(33+S.sm*3)),58]],2.3,dk(sk,.5),.16+ag*.42+max(0,S.sm)*.25);
    if(D.wrk)for(const s of[-1,1])for(let i=0;i<3;i++)line(k,[[X(s*(40+i*6)),18+i*9],[X(s*(47+i*6)),32+i*9],[X(s*(45+i*5)),46+i*8]],1.2,dk(sk,.5),.3)}});
  const fe=1-.34*max(0,y),ne=1-.34*max(0,-y);
  eye(c,X(-31),-8,ne,S,D,-1);eye(c,X(31),-8,fe,S,D,1);brow(c,X(-31),-36,ne,S,D,-1);brow(c,X(31),-36,fe,S,D,1);
  // burun
  const nx=X(0)+y*13,nw=F.n;glow(c,nx+8,26,24,dk(sk,.5),.42,17);line(c,[[X(-4)+y*3,-22],[nx-6+y*6,4],[nx-5,18]],6,lt(sk,.5),.38);line(c,[[X(7)+y*2,-20],[nx+9+y*3,6],[nx+nw*.7,20]],3.4,dk(sk,.45),.26);
  vol(c,blob([[nx-nw,24],[nx-nw*.8,15],[nx-5,9],[nx+5,9],[nx+nw*.8,15],[nx+nw,24],[nx+nw*.5,31],[nx,33.5],[nx-nw*.5,31]]),mixc(sk,'#e07a62',.2),{b:[nx-nw,9,nx+nw,34],k:6,e:0,rim:.3,sa:.5});c.fillStyle=rgb(dk(sk,.85),.75);c.fill(el(nx-nw*.42,29,3.8,2.2,-.2));c.fill(el(nx+nw*.42,29,3.8,2.2,.2));glow(c,nx-3,17,8,'#fff6e2',.6);
  mouth(c,X(0)+y*5,58+o*2,S,D);D.front&&D.front(c,S,y,X,ch);D.hair(c,S,y,X);D.top&&D.top(c,S,y,X);c.restore()}
// ---------- KADRO ----------
const glasses=(c,X,y,col,r,wd)=>{const e=(x,k)=>{const p=rr(x-25*k,-29,50*k,41,r);c.save();c.fillStyle='rgba(200,225,240,.13)';c.fill(p);c.clip(p);c.fillStyle='rgba(255,255,255,.20)';c.fill(poly([[x-22*k,12],[x-4*k,-30],[x+8*k,-30],[x-10*k,12]]));c.restore();c.save();c.translate(1.5,3);line(c,p,wd,'#1a0c14',.22);c.restore();line(c,p,wd,col);line(c,p,wd*.28,lt(col,.45),.55)};
  e(X(-31),1-.26*max(0,-y));e(X(31),1-.26*max(0,y));line(c,[[X(-7),-14],[X(0)+y*4,-18],[X(7),-14]],wd,col);if(y>-.4)line(c,[[X(-56),-16],[-72+max(0,y)*24,-12]],wd*.8,col);if(y<.4)line(c,[[X(56),-16],[72+min(0,y)*24,-12]],wd*.8,col)};
const CH={
nusret:{h:.97,skin:'#e3a985',iris:'#5a3a22',lip:'#b9695c',browC:'#55504f',browN:62,browT:11,age:.75,blush:.9,mw:1,face:{w:77,j:62,c:96,n:19},sh:112,hip:84,belly:30,sleeve:'#ece9e2',pants:'#6d6257',shoe:'#4a2c1c',
  hair(c,S,y){for(const s of[-1,1]){if(s*y>.45)continue;const bx=s<0?-74+max(0,y)*22:74+min(0,y)*22;hairStrands(c,(a,b)=>{const px=bx+s*(b-.35)*20,py=-62+a*62;return[[px,py],[px+s*5,py+8],[px+s*2,py+17]]},170,3,'#8d8a8a','#e2dfda',2.4)}
    hairStrands(c,(a,b)=>{const u=a*1.7-.85;return[[-60+y*8,-72-b*16],[-20+u*20+y*8,-104-b*7],[52+y*8,-86+b*12]]},46,8,'#7d797a','#cfcac6',2)},
  front(c,S,y,X){const mx=X(0)+y*7,o=S.m[0];hairStrands(c,(a,b)=>{const s=a<.5?-1:1,u=b*31;return[[mx+s*u*.85,40-o*1.5+u*.12],[mx+s*(u+6),45-o+u*.22],[mx+s*(u+9),51-o*1+u*.25-S.sm*2]]},230,21,'#5e5856','#c9c4be',2.3);glasses(c,X,y,hex('#2b2020'),11,6.5)}},
mert:{h:1.03,skin:'#dca07a',iris:'#3d2a1a',lip:'#b8635a',browC:'#1d1518',browN:70,browT:9,age:0,blush:.7,beard:.75,mw:1.08,face:{w:70,j:57,c:97,n:15},sh:116,hip:72,belly:4,sleeve:'#2f62b8',satin:1,pants:'#2b57a4',shoe:'#f4f4f2',sneaker:1,
  hair(c,S,y){const p=blob([[-73+y*6,-6],[-79+y*4,-50],[-64,-98],[-20,-124],[30,-124],[68,-98],[77+y*4,-52],[71+y*6,-14],[64+y*9,-46],[48+y*10,-72],[10+y*12,-82],[-34+y*12,-76],[-60+y*10,-50]]);vol(c,p,'#241a22',{b:[-80,-124,80,0],k:9,rim:.3,in:k=>{hairStrands(k,(a,b)=>{const u=(a-.5)*2;return[[u*58+y*10,-66-(1-u*u)*18],[u*70,-94-(1-u*u)*10-b*6],[u*76-4,-112-(1-u*u)*18+b*24]]},260,4,'#100a10','#6a5868',1.8);
      k.globalCompositeOperation='screen';line(k,[[-46,-92],[-14,-107],[26,-107],[50,-92]],9,'#8fa6d8',.55);line(k,[[-34,-97],[-8,-108],[20,-107]],4,'#ffffff',.7)}});for(const s of[-1,1])line(c,[[s*71+y*(s*y>0?6:20),-26],[s*69+y*(s*y>0?6:20),2]],7,'#241a22',.85)}},
sabiha:{h:.9,skin:'#ecc3a4',iris:'#4d6d7c',lip:'#c06a72',browC:'#a09a9a',browN:44,browT:6,age:1,wrk:1,blush:1.2,lash:1,mw:.88,face:{w:70,j:54,c:90,n:14},sh:92,hip:88,belly:16,sleeve:'#4a78b5',knit:1,skirt:'#4d4a63',shoe:'#5a3a3c',
  hairBack(c,S,y){vol(c,el(-y*30,-120,43,36),'#b9b6bb',{b:[-43-y*30,-156,43-y*30,-84],k:9,in:k=>hairStrands(k,(a,b)=>{const q=a*TAU,r=12+b*30;return[0,.5,1].map(v=>[cos(q+v)*r-y*30,-120+sin(q+v)*r*.84])},130,6,'#8e8a92','#f4f1ee',2)});line(c,[[-34-y*30,-112],[34-y*30,-128]],3.5,'#a8623c')},
  hair(c,S,y){const p=blob([[-72+y*6,2],[-80+y*4,-44],[-62,-96],[-16,-119],[24,-119],[64,-96],[79+y*4,-46],[71+y*6,-2],[66+y*9,-36],[46+y*10,-66],[6+y*13,-84],[-38+y*12,-68],[-62+y*10,-36]]);vol(c,p,'#bab6bb',{b:[-80,-119,80,0],k:9,in:k=>hairStrands(k,(a,b)=>{const u=(a-.5)*2;return[[y*13+u*66,-80+abs(u)**1.7*62],[u*80,-92+abs(u)**2*40-b*6],[u*52*b-y*20,-120+b*6]]},330,14,'#85818a','#fbf8f4',1.7)})},
  front(c,S,y,X){c.save();c.translate(0,lerp(0,24,S.gl||0));if(S.gl!==undefined)glasses(c,X,y,hex('#8a6a3c'),19,3.2);c.restore();for(const s of[-1,1]){if(s*y>.4)continue;const ex=s<0?-71+max(0,y)*24:71+min(0,y)*24;glow(c,ex,23,7,'#fffaf0',1);c.fillStyle='#f3ead9';c.fill(el(ex,23,4.6,4.6))}}},
cemil:{h:1,skin:'#c98f69',iris:'#2f2018',lip:'#a55c50',browC:'#1c1517',browN:95,browT:14,age:.45,blush:.6,beard:1,mw:1.05,face:{w:76,j:66,c:99,n:21},sh:114,hip:80,belly:14,sleeve:'#b8786c',plaid:1,pants:'#4b5266',shoe:'#2e2826',
  hair(c,S,y){for(const s of[-1,1])if(s*y<.45)hairStrands(c,(a,b)=>{const bx=s<0?-73+max(0,y)*22:73+min(0,y)*22;return[[bx+s*b*8,-46+a*34],[bx+s*b*8+s,-36+a*36]]},90,3,'#1c1517','#5b5054',2.4)},
  top(c,S,y){const p=blob([[-80+y*4,-46],[-86,-84],[-62,-124],[-10,-141],[44,-132],[82,-98],[82+y*4,-48],[40+y*12,-62],[-34+y*12,-62]]);vol(c,p,'#39465e',{b:[-86,-141,84,-46],k:12,tex:TX.knit,ta:.55});const b=blob([[-82+y*4,-38],[-84+y*2,-66],[-30+y*10,-84],[34+y*10,-84],[84+y*2,-66],[82+y*4,-38],[36+y*12,-55],[-32+y*12,-55]]);vol(c,b,'#465675',{b:[-84,-84,84,-38],k:7,in:k=>{for(let i=-14;i<15;i++)line(k,[[i*6+y*10,-90+abs(i)*.7],[i*6+y*10,-34]],2.2,'#1f2940',.45)}})}},
feraye:{h:.93,skin:'#e9b592',iris:'#4a2f1c',lip:'#cc4f5e',browC:'#4a2c22',browN:46,browT:7,age:.4,blush:1.3,lash:1,mw:1,face:{w:74,j:58,c:91,n:15},sh:100,hip:96,belly:26,sleeve:'#e8dcea',flor:1,skirt:'#7a3f55',shoe:'#8a4a50',
  hairBack(c){hairStrands(c,(a,b)=>{const q=a*TAU,x=cos(q)*(66+b*30),y=-50+sin(q)*(62+b*18);return[[x,y],[x+9,y-7],[x+12,y+5],[x+2,y+7]]},260,5,'#5a2f20','#b06a40',4)},hair(c,S,y){vol(c,blob([[-78+y*6,-10],[-86,-60],[-56,-112],[0,-126],[58,-110],[86,-58],[78+y*6,-10],[62+y*9,-50],[20+y*12,-72],[-34+y*12,-70],[-62+y*10,-46]]),'#5a2f20',{b:[-86,-126,86,-10],k:9});hairStrands(c,(a,b)=>{const u=(a-.5)*2,x=u*80+y*7,yy=-104+u*u*62+b*30;return[[x,yy],[x+9,yy-8],[x+13,yy+4],[x+3,yy+8]]},260,15,'#4e281c','#c07a4a',4)}},
deniz:{h:.96,skin:'#ebb893',iris:'#4b6b3a',lip:'#c9606a',browC:'#3a241c',browN:56,browT:7,age:0,blush:1,lash:1,mw:.95,face:{w:68,j:51,c:91,n:12},sh:94,hip:76,belly:0,sleeve:'#5c83b4',denim:1,pants:'#35363f',shoe:'#c8423e',
  hairBack(c,S,y){vol(c,el(10-y*24,-138,36,33),'#4a2c20',{b:[-26,-171,46,-105],k:9,in:k=>hairStrands(k,(a,b)=>{const q=a*TAU,r=8+b*26;return[0,.6,1.2].map(v=>[10-y*24+cos(q+v)*r,-138+sin(q+v)*r])},120,6,'#2c1812','#9a6444',2)})},
  hair(c,S,y){const p=blob([[-70+y*6,12],[-77+y*4,-46],[-60,-98],[-14,-120],[26,-120],[62,-96],[76+y*4,-46],[70+y*6,8],[63+y*9,-40],[40+y*10,-74],[-6+y*12,-80],[-44+y*12,-62],[-62+y*10,-30]]);vol(c,p,'#4a2c20',{b:[-77,-120,77,12],k:9,in:k=>hairStrands(k,(a,b)=>{const u=(a-.5)*2;return[[y*12+u*64,-78+abs(u)**1.7*70],[u*76,-94+u*u*34],[u*40*b,-120+b*8]]},280,14,'#2c1812','#a87450',1.8)});line(c,[[-74,-30],[-60,-108],[0,-130],[60,-108],[74,-30]],7,'#26262c');for(const s of[-1,1])vol(c,rr(s*76-11,-34,22,44,10),'#d8443f',{b:[s*76-11,-34,s*76+11,10],k:5})}}};
// ---------- GÖVDE ----------
function person(c,name,S){const D=CH[name],d=D.h*(S.s||1);c.save();c.translate(S.x,S.y);c.scale(d*S.flip,d);
  const y=S.yaw,br=S.breath*3,sh=D.sh,hp=D.hip,cx=y*20,sit=S.sit||0,lean=S.lean;
  // yer gölgesi
  if(!sit){c.save();c.filter=`blur(${10*Zof(c)}px)`;c.fillStyle='rgba(25,10,25,.5)';c.fill(el(12,4,130,19));c.restore()}
  const bob=S.walk?abs(sin(S.ph))*9:0;c.translate(0,-bob);
  // bacaklar
  const shoe=(x,yy,r,s)=>{c.save();c.translate(x,yy);c.rotate(r);if(D.sneaker){vol(c,blob([[-20,-26],[2,-30],[22,-16],[46,-9],[50,2],[-22,2]]),D.shoe,{b:[-22,-30,50,4],k:6});vol(c,rr(-23,-1,75,9,4),'#3ee0b0',{b:[-23,-1,52,8],k:3});for(let i=0;i<3;i++)line(c,[[8+i*7,-24+i*4],[15+i*7,-15+i*3]],2.4,'#e0486a');line(c,[[-14,-12],[2,-6],[16,-13]],4,'#2f62b8')}else{vol(c,blob([[-20,-24],[2,-27],[20,-15],[44,-10],[49,2],[-22,3]]),D.shoe,{b:[-22,-27,49,4],k:6,rim:.8});c.fillStyle='#1c1212';c.fill(rr(-22,0,71,6,2))}c.restore()};
  if(sit){for(const s of[-1,1]){tube(c,[s*30+20,-330],[s*32+32,-250],[s*30+34,-104],[26,20,14],mixc(D.skin,'#8a6a5a',.35));shoe(s*30+36,-84,0,s)}
    vol(c,blob([[-hp-8,-470],[0,-490],[hp+8,-470],[hp+34,-390],[hp+40,-300],[hp+30,-196],[20,-184],[-hp+4,-196],[-hp-14,-300],[-hp-18,-390]]),D.skirt,{b:[-120,-480,140,-190],k:20,tex:TX.weave,in:k=>{for(let i=-3;i<4;i++)fold(k,[[i*24+8,-370+abs(i)*12],[i*30+14,-280],[i*32+16,-190]],2.6,D.skirt);glow(k,30,-388,70,lt(D.skirt,.4),.4,28)}})}
  else{const L=(s)=>{const base=s*(D.skirt?26:32)+(s>0?6:-6);let fx=base,fy=-6,r=0;if(S.walk){const p=S.ph+(s>0?0:PI);fx=base*.35+cos(p)*74*S.walk;const l=max(0,-sin(p));fy=-6-l*46*S.walk;r=l*.45*(cos(p)<0?1:-.5)}
      const Hh=[s*hp*.42,-420],[k,a]=ik(Hh,[fx-4,fy-22],199,199,-1);shoe(fx,fy,r,s);const col=D.pants?hex(D.pants):mixc(D.skin,'#8a6a5a',.35),cc=s>0?dk(col,.16):col;tube(c,Hh,k,[a[0],a[1]+8],D.pants?[44,33,27]:[24,20,14],cc,D.pants?{tex:D.satin?null:TX.weave,rim:D.satin?.9:.5}:{})};L(1);L(-1);
    if(D.skirt){const w=S.walk?sin(S.ph)*10:0;vol(c,blob([[-hp,-460],[0,-470],[hp,-460],[hp+14,-330],[hp+22+w,-150],[20,-138],[-hp-18+w,-150],[-hp-12,-330]]),D.skirt,{b:[-110,-460,110,-140],k:20,tex:TX.weave,in:k=>{for(let i=-3;i<4;i++)fold(k,[[i*18,-430],[i*25+w*.4,-290],[i*30+w,-140]],2.6,D.skirt)}})}}
  // gövde
  c.translate(0,-430);c.rotate(lean);c.translate(0,430);const bl=D.belly;
  const T=blob([[-34,-716],[-sh*.72,-705],[-sh-2,-672],[-sh*.96,-590],[-hp-4-bl*.3-br*.4,-500],[-hp-4,-424],[0,-412],[hp+4+bl*.3,-424],[hp+6+bl+br*.5,-505],[sh*.96+bl*.2,-590],[sh+2,-672],[sh*.72,-705],[34,-716]]),TB=[-sh,-716,sh+bl,-412];
  const neck=()=>{const nk=CH[name].age==1?26:33;vol(c,blob([[-nk,-770],[nk,-770],[nk+4,-712],[nk+14,-694],[0,-672],[-nk-14,-694],[-nk-4,-712]]),dk(D.skin,.10),{b:[-34,-770,34,-680],k:9,in:k=>glow(k,6,-752,48,dk(D.skin,.65),.7,26)})};
  const collar=(col,o=1)=>{for(const s of[-1,1])vol(c,blob([[cx+s*4,-668],[cx*.6+s*30,-722],[cx*.4+s*40,-706],[cx+s*36*o,-655]]),col,{b:[-40,-722,40,-655],k:5})};
  if(name=='nusret'){vol(c,T,'#eeebe3',{b:TB,k:18});neck();const V=blob([[-sh*.70,-704],[cx-6,-560],[cx+6,-560],[sh*.70,-704],[sh*.84,-640],[sh*.88+bl*.2,-560],[hp+8+bl+br*.5,-500],[hp+6+bl*.4,-436],[0,-426],[-hp-4,-436],[-hp-6-bl*.3,-500],[-sh*.88,-590],[-sh*.84,-640]]);vol(c,V,'#8d3b41',{b:TB,k:20,tex:TX.argyle,ta:.75,in:k=>{fold(k,[[hp+10,-520],[40,-505],[10,-512]],2.4,'#8d3b41');fold(k,[[-hp,-490],[-40,-478],[-12,-486]],2.4,'#8d3b41');glow(k,cx+24,-530,72,'#ffd9b0',.20)}});
    line(c,[[-sh*.66,-704],[cx,-558],[sh*.66,-704]],7,'#6b262d');vol(c,poly([[cx-9,-674],[cx+9,-674],[cx+15,-590],[cx,-566],[cx-15,-590]]),'#2f4a6b',{b:[cx-15,-674,cx+15,-566],k:5,in:k=>{for(let i=0;i<7;i++)line(k,[[cx-20,-668+i*18],[cx+20,-684+i*18]],4,'#c9a04a',.8)}});collar('#fbf9f4');for(let i=0;i<4;i++){c.fillStyle='#d8b070';c.fill(el(cx*.9+bl*.25,-540+i*28,4.4,4.4))}
    vol(c,rr(-hp-6,-441,2*hp+12+bl*.4,21,5),'#4a2c1c',{b:[-hp,-441,hp,-420],k:4});vol(c,rr(cx-14,-444,30,27,5),'#cfa953',{b:[cx-14,-444,cx+16,-417],k:4});line(c,rr(cx-7,-437,16,13,2),2,'#5a3f14')}
  else if(name=='mert'){vol(c,T,'#f0a9b8',{b:TB,k:14});neck();vol(c,poly([[cx-20,-705],[cx+20,-705],[cx+3,-630],[cx-3,-630]]),D.skin,{b:[cx-20,-705,cx+20,-630],k:6});line(c,[[cx-19,-690],[cx,-656],[cx+19,-690]],2.6,'#e8c050');collar('#f7bccb',.9);
    for(const s of[-1,1]){const J=blob([[s*36,-716],[s*sh*.72,-706],[s*(sh+3),-672],[s*sh*.97,-590],[s*(hp+8),-500],[s*(hp+16),-402],[cx+s*10,-394],[cx+s*3,-480],[cx+s*24,-600]]);vol(c,J,'#2f62b8',{b:TB,k:18,rim:.9,in:k=>{k.save();k.globalCompositeOperation='screen';line(k,[[s*70-10,-690],[s*78-8,-600],[s*62-6,-500],[s*70-10,-410]],20,'#6fa8ff',.32);line(k,[[s*58-12,-660],[s*66-10,-580],[s*50-8,-510]],8,'#d2e6ff',.42);k.restore();fold(k,[[s*92,-560],[s*60,-540],[s*24,-505]],2.6,'#2f62b8');fold(k,[[s*88,-520],[s*56,-500],[s*20,-488]],2.2,'#2f62b8')}});
      vol(c,poly([[s*33,-716],[cx*.5+s*64,-655],[cx+s*42,-632],[cx+s*4,-500],[cx+s*24,-612]]),'#214c96',{b:[-60,-716,60,-500],k:7,rim:.9})}
    c.fillStyle='#1b2c50';c.fill(el(cx+3,-480,6,6));vol(c,poly([[-72,-622],[-62,-642],[-55,-626],[-46,-640],[-40,-620]]),'#ffd34d',{b:[-72,-642,-40,-620],k:3})}
  else if(name=='sabiha'){vol(c,T,'#f4efe6',{b:TB,k:14});neck();for(let i=0;i<5;i++)line(c,[[cx-26,-640+i*40],[cx,-634+i*40],[cx+26,-640+i*40]],1.2,'#b9aa98',.5);const R=11;for(let i=-R;i<=R;i++){const a=i/R,px=cx*.6+a*50,py=-672-a*a*36+0;c.fillStyle='#fffdf8';c.fill(el(px,py,8,8));line(c,el(px,py,5,5),1.2,'#c9b9a4',.9)}
    for(const s of[-1,1]){const J=blob([[s*36,-714],[s*sh*.72,-705],[s*(sh+4),-672],[s*sh,-590],[s*(hp+12),-500],[s*(hp+14),-402],[cx+s*26,-392],[cx+s*22,-520],[cx+s*34,-650]]);vol(c,J,'#4a78b5',{b:TB,k:18,tex:TX.knit,ta:.5,in:k=>{fold(k,[[s*90,-560],[s*62,-538],[s*40,-520]],3,'#4a78b5')}});line(c,[[cx*.6+s*37,-706],[cx+s*33,-645],[cx+s*22,-520],[cx+s*25,-396]],9,'#3a639b');for(let i=0;i<5&&s>0;i++){vol(c,el(cx+24-i*.6,-610+i*48,5.5,5.5),'#f0e6d2',{b:[cx+18,-616+i*48,cx+30,-604+i*48],k:2})}}
    for(let i=-8;i<=8;i++){const a=i/8;glow(c,cx*.7+a*37,-662+(1-a*a)*20-6,7,'#ffffff',.9);c.fillStyle='#efe3d0';c.fill(el(cx*.7+a*37,-662+(1-a*a)*20-6,4.6,4.6));c.fillStyle='rgba(255,255,255,.9)';c.fill(el(cx*.7+a*37-1.5,-664+(1-a*a)*20-6,1.4,1.4))}}
  else if(name=='cemil'){vol(c,T,'#d9c4ba',{b:TB,k:16,tex:TX.plaid,ta:.95});neck();collar('#c98f84');for(const s of[-1,1]){const J=blob([[s*40,-716],[s*sh*.76,-705],[s*sh*.86,-640],[s*sh*.92,-570],[s*(hp+10)+bl*.4*(s>0),-500],[s*(hp+8),-414],[cx+s*4,-408],[cx+s*5,-560],[cx+s*26,-660]]);vol(c,J,'#6b7046',{b:TB,k:18,tex:TX.weave,ta:.5,in:k=>{fold(k,[[s*88,-540],[s*54,-522],[s*20,-528]],2.6,'#6b7046')}});vol(c,rr(s*56-27,-520,54,56,6),'#5f643d',{b:[s*56-27,-520,s*56+27,-464],k:6});vol(c,rr(s*56-29,-524,58,17,5),'#757a4e',{b:[s*56-29,-524,s*56+29,-507],k:4});c.fillStyle='#c9a65a';c.fill(el(s*56,-511,3.4,3.4))}
    line(c,[[cx+1,-655],[cx,-410]],2.5,'#33361f',.8);for(let i=0;i<9;i++)line(c,[[cx-3,-640+i*26],[cx+4,-638+i*26]],2.4,'#c9b070',.8);vol(c,rr(60,-534,7,28,3),'#d8a02c',{b:[60,-534,67,-506],k:2})}
  else{vol(c,T,D.denim?'#5c83b4':'#efe6f0',{b:TB,k:18,tex:D.flor?TX.flor:TX.weave,ta:D.flor?.95:.5});neck();collar(D.denim?'#4a6f9e':'#f3dbe6')}
  // baş
  c.save();c.translate(y*9,-738);c.rotate(S.tilt);c.translate(0,-62+S.nod*8);head(c,D,S);c.restore();
  if(S.behind)S.behind(c);
  // kollar
  const so=D.plaid?{tex:TX.plaid,ta:.95}:D.knit?{tex:TX.knit,ta:.5}:D.flor?{tex:TX.flor,ta:.95}:D.denim?{tex:TX.weave,ta:.6}:D.satin?{rim:.95}:{};
  const arm=(s,h)=>{const A=[s*(sh-14)*(1-.06*abs(y)),-668],[e,t]=[1,-1].map(q=>ik(A,[h[0],h[1]],150,148,q)).sort((p,q)=>(q[0][1]+s*q[0][0]*.3)-(p[0][1]+s*p[0][0]*.3))[0],w=D.satin?[35,28,22]:D.knit?[32,27,21]:[33,27,20];const a=h[2]??atan2(t[1]-e[1],t[0]-e[0]);
    if(h[5])h[5](c,t[0],t[1],a);tube(c,A,e,t,w,D.sleeve,so);const ca=atan2(t[1]-e[1],t[0]-e[0]);c.save();c.translate(t[0],t[1]);c.rotate(ca);vol(c,rr(-13,-w[2]+1,17,2*w[2]-2,6),D.satin?'#f7bccb':D.knit?'#3a639b':dk(D.sleeve,.08),{b:[-13,-20,4,20],k:4});if(D.satin&&s<0){vol(c,rr(2,-15,10,30,4),'#e2b93c',{b:[2,-15,12,15],k:3});c.fillStyle='#fff8d8';c.fill(el(7,-2,6,7))}c.restore();
    hand(c,t[0]+cos(ca)*3,t[1]+sin(ca)*3,a,h[4],D.skin,1.12,h[7]??(sin(a)>.5?-s:s));if(h[6])h[6](c,t[0]+cos(a)*24,t[1]+sin(a)*24,a)};
  arm(1,S.hf);arm(-1,S.hn);c.restore()}
