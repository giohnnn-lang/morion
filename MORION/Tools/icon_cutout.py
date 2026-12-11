"""Cut the item out of a framed "card" icon (Gemini icon sheets, sliced by slice_icons.py) so it can sit on a
soft slot or lie in the world as the item itself, with no card frame or dark card background.
Usage: python icon_cutout.py <src_dir> <out_dir> [id ...]   (no ids = every png in src_dir)
Method: find the card, drop its frame and ornamented corners, fit a smooth quadratic to the card background
sampled just inside the frame, flood-fill the background from there (plus background pockets the item
encloses), keep the item's big pieces, soft-matte the edge by colour distance to the fitted background and
un-mix that background out of edge colours, fade leftover glow in the card's own tint on the outer rim
(skipped when the item shares the card's hue), crop and recentre at 216 px on a 256 px transparent canvas."""
import sys, os, numpy as np
from PIL import Image, ImageFilter
from collections import deque
def components(mask):
    h,w=mask.shape; lab=np.zeros((h,w),np.int32); sizes=[0]; n=0
    ys,xs=np.nonzero(mask)
    for y,x in zip(ys,xs):
        if lab[y,x]: continue
        n+=1; lab[y,x]=n; q=deque([(y,x)]); c=0
        while q:
            cy,cx=q.popleft(); c+=1
            for ny,nx in ((cy+1,cx),(cy-1,cx),(cy,cx+1),(cy,cx-1)):
                if 0<=ny<h and 0<=nx<w and mask[ny,nx] and not lab[ny,nx]:
                    lab[ny,nx]=n; q.append((ny,nx))
        sizes.append(c)
    return lab,sizes
def smooth(x): return x*x*(3-2*x)
def cut(name, frame=25, corner=34, t0=0.09, t1=0.25):
    im=np.asarray(Image.open(os.path.join(SRC,name+'.png')).convert('RGBA')).astype(float)/255
    rgb=im[...,:3]; h,w,_=rgb.shape
    lum=rgb@np.array([0.3,0.59,0.11])
    card=(im[...,3]>0.5)&(lum>0.02)
    ys,xs=np.nonzero(card); X0,X1,Y0,Y1=xs.min(),xs.max(),ys.min(),ys.max()
    x0,x1,y0,y1=X0+frame,X1-frame,Y0+frame,Y1-frame
    inner=np.zeros((h,w),bool); inner[y0:y1+1,x0:x1+1]=True
    # cut the ornamented corners
    for cy,cx in ((y0,x0),(y0,x1),(y1,x0),(y1,x1)):
        yy,xx=np.ogrid[:h,:w]
        inner&=~((np.abs(yy-cy)<corner-frame+4)&(np.abs(xx-cx)<corner-frame+4)&((np.abs(yy-cy)+np.abs(xx-cx))<(corner-frame)*1.2))
    # seed ring: band 2..9 px inside the inner rect, middle 70% of each side
    seeds=np.zeros((h,w),bool)
    mx=int((x1-x0)*0.15); my=int((y1-y0)*0.15)
    seeds[y0+2:y0+9,x0+mx:x1-mx]=True; seeds[y1-8:y1-1,x0+mx:x1-mx]=True
    seeds[y0+my:y1-my,x0+2:x0+9]=True; seeds[y0+my:y1-my,x1-8:x1-1]=True
    # fit quadratic background (per channel) robustly to seed samples
    sy,sx=np.nonzero(seeds); u=(sx-128)/128.; v=(sy-128)/128.
    A=np.stack([np.ones_like(u),u,v,u*u,v*v,u*v],1)
    yy,xx=np.mgrid[:h,:w]; U=(xx-128)/128.; V=(yy-128)/128.
    AA=np.stack([np.ones_like(U),U,V,U*U,V*V,U*V],-1)
    bg=np.zeros_like(rgb)
    for ch in range(3):
        b=rgb[sy,sx,ch]; keep=np.ones(len(b),bool)
        for it in range(3):
            coef,*_=np.linalg.lstsq(A[keep],b[keep],rcond=None)
            r=np.abs(A@coef-b); keep=r<max(0.03,np.percentile(r,70)*1.5)
        bg[...,ch]=AA@coef
    # the centre of the card is a bit brighter than the ring predicts: allow lighter bg there
    d=np.sqrt(((rgb-bg)**2).sum(-1))
    bgish=(d<t0*1.6)&inner
    reach=np.zeros((h,w),bool); q=deque()
    for y,x in zip(*np.nonzero(seeds&bgish)): reach[y,x]=True; q.append((y,x))
    while q:
        cy,cx=q.popleft()
        for ny,nx in ((cy+1,cx),(cy-1,cx),(cy,cx+1),(cy,cx-1)):
            if inner[ny,nx] and not reach[ny,nx] and bgish[ny,nx]: reach[ny,nx]=True; q.append((ny,nx))
    fg=inner&~reach
    # background pockets enclosed by the item (inside a ring, a cord loop) are background too
    labb,sb=components(bgish&fg)
    for i,sz in enumerate(sb):
        if i and sz>=40: fg&=~(labb==i)
    lab,sizes=components(fg)
    big=max(sizes); keep=np.zeros_like(fg)
    for i,s in enumerate(sizes):
        if i and s>=max(150,big*0.05): keep|=lab==i
    # fill only tiny pinholes (non-background specks inside the item)
    holes=inner&~keep&~bgish; lab2,s2=components(holes)
    for i,sz in enumerate(s2):
        if i and sz<40: keep|=lab2==i
    # soft matte at the edge: alpha from colour distance to the background, restricted to a band
    K=Image.fromarray(keep.astype(np.uint8)*255)
    grow=np.asarray(K.filter(ImageFilter.MaxFilter(5))).astype(bool)
    core=np.asarray(K.filter(ImageFilter.MinFilter(3))).astype(bool)
    a=np.clip((d-t0)/(t1-t0),0,1); a=smooth(a)
    alpha=np.where(core,1.0,np.where(grow,a,0.0))
    # glow left over in the card's own colour (a lighter patch of the background behind the item) fades out
    W=np.array([0.3,0.59,0.11]); lb=bg@W
    cp=rgb-lum[...,None]; cb=bg-lb[...,None]
    cosang=(cp*cb).sum(-1)/(np.linalg.norm(cp,axis=-1)*np.linalg.norm(cb,axis=-1)+1e-6)
    tinted=(cosang>0.82)&(np.linalg.norm(cp,axis=-1)>0.035)
    alum=smooth(np.clip((lum-lb-0.22)/0.35,0,1))
    # only the outer rim (within 6 px of the outside), never around holes inside the item
    labo,so=components(~keep)
    outside=np.isin(labo,np.unique(np.concatenate([labo[0,:],labo[-1,:],labo[:,0],labo[:,-1]])))&~keep
    rim=np.asarray(Image.fromarray(outside.astype(np.uint8)*255).filter(ImageFilter.MaxFilter(13))).astype(bool)
    deepc=np.asarray(K.filter(ImageFilter.MinFilter(9))).astype(bool)&(np.linalg.norm(cp,axis=-1)>0.035)
    same=float(np.mean(cosang[deepc]>0.82)) if deepc.any() else 1.0
    if same<0.35: alpha=np.where(tinted&rim,np.minimum(alpha,alum),alpha)
    # drop specks that became islands
    labs,ss=components(alpha>0.5); bigs=max(ss) if len(ss)>1 else 0
    for i,sz in enumerate(ss):
        if i and sz<max(60,bigs*0.03): alpha[labs==i]=0
    alpha=np.asarray(Image.fromarray((alpha*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6))).astype(float)/255
    ad=np.maximum(alpha,1e-3)[...,None]
    col=np.clip((rgb-(1-alpha[...,None])*bg)/ad,0,1)
    col=np.where(alpha[...,None]>0.98,rgb,col)
    out=np.dstack([col,alpha])
    ys,xs=np.nonzero(alpha>0.04)
    crop=Image.fromarray((out*255).astype(np.uint8)).crop((xs.min(),ys.min(),xs.max()+1,ys.max()+1))
    s=216/max(crop.size); crop=crop.resize((max(1,round(crop.size[0]*s)),max(1,round(crop.size[1]*s))),Image.LANCZOS)
    c=Image.new('RGBA',(256,256),(0,0,0,0)); c.paste(crop,((256-crop.size[0])//2,(256-crop.size[1])//2))
    return c
if __name__=='__main__':
    SRC,OUT=sys.argv[1],sys.argv[2]
    os.makedirs(OUT,exist_ok=True)
    names=sys.argv[3:] or [f[:-4] for f in sorted(os.listdir(SRC)) if f.endswith('.png')]
    for n in names:
        cut(n).save(os.path.join(OUT,n+'.png'))
        print('cut',n)
