// Ortak araçlar: rastgelelik, renk, yumuşak hacim gölgesi, eğriler
const TAU=Math.PI*2,{sin,cos,abs,min,max,PI,hypot,atan2,sqrt,floor}=Math;
const clamp=(x,a=0,b=1)=>x<a?a:x>b?b:x,lerp=(a,b,t)=>a+(b-a)*t,ss=(a,b,x)=>{x=clamp((x-a)/(b-a));return x*x*(3-2*x)};
const rng=s=>()=>{s|=0;s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};
const H2=(x,y)=>{let n=Math.imul(x|0,374761393)+Math.imul(y|0,668265263)|0;n=Math.imul(n^n>>>13,1274126177);return((n^n>>>16)>>>0)/4294967296};
const vn=(x,y)=>{const i=floor(x),j=floor(y),u=x-i,v=y-j,a=u*u*(3-2*u),b=v*v*(3-2*v);return lerp(lerp(H2(i,j),H2(i+1,j),a),lerp(H2(i,j+1),H2(i+1,j+1),a),b)};
const fbm=(x,y,o=4)=>{let s=0,a=.5;for(let i=0;i<o;i++){s+=a*vn(x,y);x=x*2.03+17;y=y*2.03+31;a*=.5}return s};
const wob=(t,s=0)=>(vn(t,s*7.3+1.5)-.5)*2;                       // yumuşak rastgele salınım
const hex=h=>Array.isArray(h)?h:[1,3,5].map(i=>parseInt(h.substr(i,2),16));
const rgb=(c,a=1)=>`rgba(${c.map(v=>clamp(v,0,255)|0)},${a})`,mixc=(a,b,t)=>hex(a).map((v,i)=>lerp(v,hex(b)[i],t));
const dk=(c,k)=>mixc(c,[38,18,40],k),lt=(c,k)=>mixc(c,[255,240,210],k);
const mk=(w,h)=>{const c=document.createElement('canvas');c.width=w;c.height=h;return c};
function spline(p,P,closed){const n=P.length,g=i=>closed?P[(i+n)%n]:P[clamp(i,0,n-1)];p.moveTo(...P[0]);
  for(let i=0;i<(closed?n:n-1);i++){const a=g(i-1),b=g(i),c=g(i+1),d=g(i+2);p.bezierCurveTo(b[0]+(c[0]-a[0])/6,b[1]+(c[1]-a[1])/6,c[0]-(d[0]-b[0])/6,c[1]-(d[1]-b[1])/6,c[0],c[1])}if(closed)p.closePath();return p}
const blob=P=>spline(new Path2D,P,true),curve=P=>spline(new Path2D,P,false);
const poly=P=>{const p=new Path2D;P.forEach((q,i)=>i?p.lineTo(...q):p.moveTo(...q));p.closePath();return p};
const rr=(x,y,w,h,r)=>{const p=new Path2D;p.roundRect(x,y,w,h,r);return p},el=(x,y,a,b,r=0)=>{const p=new Path2D;p.ellipse(x,y,a,b,r,0,TAU);return p};
const Zof=c=>{const m=c.getTransform();return sqrt(abs(m.a*m.d-m.b*m.c))};
function inner(c,p,col,bl,dx,dy,a){const Z=Zof(c),v=new Path2D;v.rect(-6000,-6000,12000,12000);v.addPath(p);c.save();c.shadowColor=rgb(hex(col),a);c.shadowBlur=bl*Z;c.shadowOffsetX=dx*Z;c.shadowOffsetY=dy*Z;c.fillStyle=rgb(hex(col),1);c.fill(v,'evenodd');c.restore()}
// Hacimli dolgu: ışık sol üstten; koyu iç gölge sağ altta, sıcak kenar ışığı solda
function vol(c,p,col,o={}){const b=o.b||[-90,-90,90,90],k=o.k??10;col=hex(col);
  const g=c.createLinearGradient(b[0],b[1],lerp(b[0],b[2],.8),b[3]);g.addColorStop(0,rgb(lt(col,.14)));g.addColorStop(.45,rgb(col));g.addColorStop(1,rgb(dk(col,.26)));
  c.save();c.fillStyle=g;c.fill(p);c.clip(p);
  if(o.tex){c.save();c.globalAlpha=o.ta??.35;c.globalCompositeOperation=o.tm||'multiply';c.fillStyle=o.tex;c.fillRect(b[0]-60,b[1]-60,b[2]-b[0]+120,b[3]-b[1]+120);c.restore()}
  if(o.in)o.in(c);
  inner(c,p,dk(col,.72),k*1.7,-k,-k*.7,o.sa??.62);if(o.rim!==0)inner(c,p,lt(col,.65),k*.5,k*.28,k*.28,o.rim??.55);
  c.restore();if(o.e!==0){c.save();c.lineWidth=o.e||1.7;c.strokeStyle=rgb(dk(col,.75),.55);c.stroke(p);c.restore()}}
const line=(c,P,w,col,a=1)=>{c.save();c.globalAlpha*=a;c.lineCap='round';c.lineJoin='round';c.lineWidth=w;c.strokeStyle=Array.isArray(col)?rgb(col):col;c.stroke(P instanceof Path2D?P:curve(P));c.restore()};
const fold=(c,P,w,col)=>{line(c,P,w*2.2,dk(col,.5),.22);line(c,P,w,dk(col,.7),.42);line(c,P.map(q=>[q[0]-w*.9,q[1]-w*.5]),w*.7,lt(col,.4),.32)};
const glow=(c,x,y,r,col,a,ry)=>{c.save();c.translate(x,y);c.scale(1,(ry||r)/r);const g=c.createRadialGradient(0,0,0,0,0,r);g.addColorStop(0,rgb(hex(col),a));g.addColorStop(.5,rgb(hex(col),a*.42));g.addColorStop(1,rgb(hex(col),0));c.fillStyle=g;c.fillRect(-r,-r,2*r,2*r);c.restore()};
// Uzuv: omuz-dirsek-bilek boyunca incelen tüp
function tube(c,A,B,C,w,col,o={}){
  if(!o.seg){let d=abs(atan2(C[1]-B[1],C[0]-B[0])-atan2(B[1]-A[1],B[0]-A[0]));if(d>PI)d=TAU-d;if(d>1.15){const M=(P,Q)=>[(P[0]+Q[0])/2,(P[1]+Q[1])/2],e=w[1]*1.04;tube(c,A,M(A,B),B,[w[0],(w[0]+w[1])/2,e],col,{...o,seg:1,ec:1});tube(c,B,M(B,C),C,[e,(w[1]+w[2])/2,w[2]],col,{...o,seg:1});return}}const L=[],R=[],n=16,mid=[];for(let i=0;i<=n;i++){const u=i/n,q=(a,b,d)=>{const s=.5;const m1=lerp(a,b,min(1,u*2)),m2=lerp(b,d,max(0,u*2-1));const lin=u<.5?m1:m2,qd=(1-u)*(1-u)*a+2*u*(1-u)*(2*b-(a+d)/2)+u*u*d;return lerp(lin,qd,.55)};mid.push([q(A[0],B[0],C[0]),q(A[1],B[1],C[1])])}
  mid.forEach((m,i)=>{const a=mid[max(0,i-1)],b=mid[min(n,i+1)],d=hypot(b[0]-a[0],b[1]-a[1])||1,nx=-(b[1]-a[1])/d,ny=(b[0]-a[0])/d,u=i/n,W=(u<.5?lerp(w[0],w[1],u*2):lerp(w[1],w[2],u*2-1))*(o.cap===0?1:min(1,.72+u*3));let wl=W,wr=W;if(i>0&&i<n){const p=mid[i-1],q=mid[i+1],c1=(m[0]-p[0])*(q[1]-m[1])-(m[1]-p[1])*(q[0]-m[0]),l1=hypot(m[0]-p[0],m[1]-p[1]),l2=hypot(q[0]-m[0],q[1]-m[1]),an=Math.asin(clamp(c1/(l1*l2+1e-6),-1,1)),rad=(l1+l2)/2/(abs(an)+1e-4)*.92;if(an>0)wl=min(W,max(W*.35,rad));else wr=min(W,max(W*.35,rad))}L.push([m[0]+nx*wl,m[1]+ny*wl]);R.push([m[0]-nx*wr,m[1]-ny*wr])});
  for(const Q of[L,R])for(let i=1;i<=n;i++){const d=(Q[i][0]-Q[i-1][0])*(mid[i][0]-mid[i-1][0])+(Q[i][1]-Q[i-1][1])*(mid[i][1]-mid[i-1][1]);if(d<=0)Q[i]=[Q[i-1][0]+(mid[i][0]-mid[i-1][0])*.05,Q[i-1][1]+(mid[i][1]-mid[i-1][1])*.05]}
  const d0=hypot(mid[1][0]-mid[0][0],mid[1][1]-mid[0][1])||1,cap=o.cap===0?[]:[[mid[0][0]-(mid[1][0]-mid[0][0])/d0*w[0]*.75,mid[0][1]-(mid[1][1]-mid[0][1])/d0*w[0]*.75]];
  const E=mid[n],E1=mid[n-1],de=hypot(E[0]-E1[0],E[1]-E1[1])||1,ecp=o.ec?[[E[0]+(E[0]-E1[0])/de*w[2]*.85,E[1]+(E[1]-E1[1])/de*w[2]*.85]]:[];const p=blob([...cap,...L,...ecp,...R.reverse()]),xs=mid.map(m=>m[0]),ys=mid.map(m=>m[1]);
  vol(c,p,col,{b:[min(...xs)-w[0],min(...ys)-w[0],max(...xs)+w[0],max(...ys)+w[0]],k:w[0]*.42,...o,in:k=>{o.in&&o.in(k);
    if(!o.seg)for(const j of[-1,0,1]){const d=o.fd||0,m=mid[8+j*2];const nn=L[8+j*2],r=R[n-8-j*2]||nn;fold(k,[[lerp(nn[0],r[0],.05),lerp(nn[1],r[1],.05)],[m[0]+j*3,m[1]+4+j*3],[lerp(nn[0],r[0],.7),lerp(nn[1],r[1],.7)+3]],1.9,col)}}});return p}
function ik(A,T,l1,l2,bend){let dx=T[0]-A[0],dy=T[1]-A[1],d=hypot(dx,dy)||1e-3;if(d>l1+l2-1){const k=(l1+l2-1)/d;T=[A[0]+dx*k,A[1]+dy*k];dx*=k;dy*=k;d=l1+l2-1}const a=atan2(dy,dx),q=Math.acos(clamp((l1*l1+d*d-l2*l2)/(2*l1*d),-1,1));return[[A[0]+cos(a+q*bend)*l1,A[1]+sin(a+q*bend)*l1],T]}
function texc(w,h,f){const c=mk(w,h),x=c.getContext('2d'),I=x.createImageData(w,h);for(let j=0,i=0;j<h;j++)for(let k=0;k<w;k++,i+=4){const v=f(k,j);I.data[i]=v[0];I.data[i+1]=v[1];I.data[i+2]=v[2];I.data[i+3]=v[3]??255}x.putImageData(I,0,0);return c}
