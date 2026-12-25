# 读 UnityFS 包（含方舟改过的 LZ4），把其中的文件原样拆出来。只读源文件。
import sys,os,struct,lzma
def lz4(d,n,ak):
    d=bytearray(d); o=bytearray(); i=0; L=len(d)
    while i<L:
        t=d[i]; i+=1; lit,mat=(t&15,t>>4) if ak else (t>>4,t&15)
        if lit==15:
            while True:
                b=d[i]; i+=1; lit+=b
                if b!=255: break
        o+=d[i:i+lit]; i+=lit
        if i>=L: break
        off=(d[i]<<8|d[i+1]) if ak else (d[i]|d[i+1]<<8); i+=2
        if mat==15:
            while True:
                b=d[i]; i+=1; mat+=b
                if b!=255: break
        mat+=4; s=len(o)-off
        if s<0 or off==0: raise ValueError('bad offset')
        if off>=mat: o+=o[s:s+mat]
        else:
            seg=bytes(o[s:]); o+=(seg*(mat//off+1))[:mat]
    if len(o)!=n: raise ValueError((len(o),n))
    return bytes(o)
def dec(d,n,c):
    if c==0: return d
    if c==1: return lzma.decompress(d[:5]+struct.pack('<Q',n)+d[5:],lzma.FORMAT_ALONE)
    if c in(2,3): return lz4(d,n,False)
    if c==4: return lz4(d,n,True)
    raise ValueError(c)
def unpack(p):
    b=open(p,'rb').read(); assert b[:7]==b'UnityFS',b[:16]; q=8; ver=struct.unpack('>I',b[q:q+4])[0]; q+=4
    for _ in range(2): q=b.index(0,q)+1
    size,ci,ui,fl=struct.unpack('>QIII',b[q:q+20]); q+=20
    if ver>=7: q=(q+15)&~15
    if fl&0x80: info=b[len(b)-ci:]
    else: info=b[q:q+ci]; q+=ci
    info=dec(info,ui,fl&63)
    if fl&0x200: q=(q+15)&~15
    r=16; nb=struct.unpack('>I',info[r:r+4])[0]; r+=4; out=bytearray()
    for _ in range(nb):
        u,c,f=struct.unpack('>IIH',info[r:r+10]); r+=10; out+=dec(b[q:q+c],u,f&63); q+=c
    nn=struct.unpack('>I',info[r:r+4])[0]; r+=4
    for _ in range(nn):
        off,sz,f=struct.unpack('>QQI',info[r:r+20]); r+=20; e=info.index(0,r); yield info[r:e].decode(),bytes(out[off:off+sz]); r=e+1
if __name__=='__main__':
    for p in sys.argv[2:]:
        d=os.path.join(sys.argv[1],os.path.basename(p)); os.makedirs(d,exist_ok=True)
        for n,x in unpack(p):
            open(os.path.join(d,os.path.basename(n)),'wb').write(x); i=x.find(b'3.8.'); print(os.path.basename(p),n,len(x),'skel版本',x[i:i+7] if i>=0 else None,'atlas',x.count(b'\nformat: '))
            j=0
            while (j:=x.find(b'\nsize: ',j+1))>=0: print('   ',x[max(0,j-60):j+30])
