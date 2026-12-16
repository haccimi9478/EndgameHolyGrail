"""Generate a seamless linear stone atlas: veins, reef value, two reef slopes."""
import numpy as np
from scipy.ndimage import map_coordinates
from PIL import Image
from pathlib import Path
rng=np.random.default_rng(412)
N=1024
y,x=np.mgrid[:N,:N].astype('f')/N
def noise(n,u=x,v=y):
    a=rng.standard_normal((n,n)).astype('f')
    return map_coordinates(a,[v*n,u*n],order=3,mode='grid-wrap')
def fb(n,h=.54):
    return sum(noise(n*2**i)*h**i for i in range(8) if n*2**i<=768)
u=x+.021*fb(5,.57)
v=y+.022*fb(5,.56)
def vein(z,w):
    return np.exp(-(z/w)**2)
z=np.sin(6.283185*(2*v-2*u))+.34*noise(6,u,v)+.045*fb(36)
m=.955+.021*fb(6)-(.38*vein(z,.062)+.097*vein(z,.19))*np.clip(.65+.39*fb(4),.08,1)
m-=.17*vein(z+.24*fb(10),.051)+.115*vein(noise(7,u,v),.06)
h=fb(9,.73)*.43-abs(fb(13,.63))*.45+.29*fb(55,.71)
r=.61+.115*h+.036*fb(150)-.18*vein(fb(10),.09)
def slope(i):
    return .5+(np.roll(h,3,i)-np.roll(h,-3,i))*.24
data=np.stack([m,r,slope(1),slope(0)],-1)
out=Path(__file__).resolve().parents[2]/'Assets/_HGW/Art/Locations/GrailMap/StoneDetail.png'
Image.fromarray(np.uint8(np.clip(data*255,0,255))).save(out)
