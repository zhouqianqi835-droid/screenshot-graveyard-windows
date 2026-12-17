"""Find equations before reading them. Kept separate from interactive drawing."""
from formula import np, session, recognize, serve
import cv2

cv2.setNumThreads(1)
detector=session("pix2text-mfd-1.5.onnx","40d4fc852d99bcbf25a9478897d2f49fbbb8f7fdd6569c088cd1c31386293bd7")

def boxes(frame):
    h,w=frame.shape[:2]
    ratio=min(768.0/max(w,h),2.)
    rw,rh=max(1,round(w*ratio)),max(1,round(h*ratio))
    img=cv2.resize(frame,(rw,rh),interpolation=cv2.INTER_AREA if ratio<1 else cv2.INTER_LINEAR)
    if np.median(img[::8,::8])<110:
        img=255-img
    # Preserve aspect ratio, with comfortable margins for tight screenshots.
    width,height=[max(320,((n+63)//32)*32) for n in (rw,rh)]
    dx,dy=(width-rw)//2,(height-rh)//2
    padded=np.full((height,width,3),245,np.uint8)
    padded[dy:dy+rh,dx:dx+rw]=img[:,:,::-1]
    pixels=np.ascontiguousarray(padded.transpose(2,0,1)[None],dtype=np.float32)/255
    output=detector.run(None,{"images":pixels})[0][0].T
    scores=output[:,4:].max(axis=1)
    selected=[]
    for i in np.argsort(-scores):
        if scores[i]<0.52 or len(selected)>=6:
            break
        cx,cy,bw,bh=output[i,:4]
        a=max(0,int((cx-bw/2-dx)/ratio)-3)
        b=max(0,int((cy-bh/2-dy)/ratio)-3)
        c=min(w,int((cx+bw/2-dx)/ratio)+4)
        d=min(h,int((cy+bh/2-dy)/ratio)+4)
        if c-a<18 or d-b<9:continue
        if any(max(0,min(c,r)-max(a,l))*max(0,min(d,z)-max(b,t)) >
               .5*min((c-a)*(d-b),(r-l)*(z-t)) for l,t,r,z in selected):
            continue
        selected.append((a,b,c,d))
    return sorted(selected,key=lambda box:(box[1],box[0]))

def read_math(frame):
    results=[]
    for x,y,r,b in boxes(frame):
        crop=frame[y:b,x:r]
        gray=cv2.cvtColor(crop,cv2.COLOR_BGR2GRAY)
        if np.median(gray)<110:gray=255-gray
        mask=cv2.threshold(gray,0,255,cv2.THRESH_BINARY_INV+cv2.THRESH_OTSU)[1]
        left,top,w,h=cv2.boundingRect(mask)
        if w<8 or h<6:continue
        text=recognize(crop[top:top+h,left:left+w],limit=105)
        if text and not text.startswith(("^","_")) and text not in results:
            results.append(text)
    return "\n".join(results)

if __name__=="__main__":
    serve(read_math)
