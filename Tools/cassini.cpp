// Bake scientific rasters into one GPU atlas (reflectance, east and north slopes)
// and a signed metre grid. Both USGS products are uncompressed LE float32,
// planetocentric simple cylindrical, central meridian 180 E, radius 256200 m.
// clang++ -O3 -std=c++17 Tools/cassini.cpp -o /tmp/cassini
// /tmp/cassini DEM.tif mosaic.tif /tmp/ice.rgb Assets/Resources/Flight/Relief.bytes
// magick -size 8192x4096 -depth 8 rgb:/tmp/ice.rgb -define png:color-type=2 Assets/Resources/Flight/Maps/Schenk.png
#include <algorithm>
#include <cmath>
#include <fstream>
#include <vector>
#include <stdexcept>
#include <cstdint>
using namespace std;
struct Raster {
    int w,h; double left,top,scale;
    vector<float> data;
    Raster(const char* file,int width,int height,int start,double x,double y,int step):
      w(width),h(height),left(x),top(y),scale(256200*M_PI/step),data(w*h){
        ifstream in(file,ios::binary);
        if(!in.seekg(start).read((char*)data.data(),w*h*4))throw runtime_error("Incomplete GeoTIFF");
        for(int j=0;j<h;j++){
            float* p=&data[j*w];
            int last=-1;
            for(int i=0;i<w;i++)if(p[i]>-10 && p[i]<30000){
                if(i>last+1)fill(p+last+1,p+i,p[i]);
                last=i;
            }
            if(last<0)fill(p,p+w,j?data[(j-1)*w]:(step==200?0:10800));
            else fill(p+last+1,p+w,p[last]);
        }
    }
    float at(double u,double v)const{
        double x=clamp((u-floor(u)-.5)*2*scale+left-.5,1.,w-2.);
        double y=clamp((.5-v)*scale+top-.5,2.,h-2.);
        int i=int(y)*w+int(x);
        float a=x-int(x),b=y-int(y);
        return (1-b)*((1-a)*data[i]+a*data[i+1])+b*((1-a)*data[i+w]+a*data[i+w+1]);
    }
};
int main(int argc,char** argv){
    if(argc!=5)return 1;
    Raster dem(argv[1],8049,4025,24823,4025,2013,200);
    Raster map(argv[2],16098,8049,48967,8049,4025,100);
    ofstream tex(argv[3],ios::binary),grid(argv[4],ios::binary);
    auto byte=[](float val){return (unsigned char)clamp(roundf(val),0.f,255.f);};
    // Give the southern 45 degrees half of the rows. The first 45 degrees
    // have nearly the full source north-south resolution.
    for(int j=4095;j>=0;j--){
        double t=(j+.5)/4096, v=t<.5?t*.5:(t-.5)*1.5+.25;
        double stride=1./(2*M_PI*256200)*300/max(.03,sin(M_PI*v));
        for(int i=0;i<8192;i++){
            double u=(i+.5)/8192;
            double dv=300/(M_PI*256200);
            float dx=(dem.at(u+stride,v)-dem.at(u-stride,v))/.6;
            float dy=(dem.at(u,v+dv)-dem.at(u,v-dv))/.6;
            float pixel=0;
            for(int k:{-1,1})for(int l:{-1,1})
                pixel+=map.at(u+k*.25/8192,v+l*(t<.5?.125:.375)/4096)*.25f;
            tex.put(byte(146+(pixel-10800)*.037f));
            tex.put(byte(128+dx*245));tex.put(byte(128+dy*245));
        }
    }
    for(int j=0;j<1024;j++)for(int i=0;i<2048;i++){
        double v=(j+.5)/1024;
        int16_t h=round(1000*dem.at((i+.5)/2048,v<.5?v*.5:(v-.5)*1.5+.25));
        grid.write((char*)&h,2);
    }
    return (!grid||!tex)?2:0;
}
