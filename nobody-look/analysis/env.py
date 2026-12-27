import numpy as np,scipy.io.wavfile as w
from scipy.signal import butter,sosfiltfilt
sr,a=w.read('a.wav');a=a[int(.25*sr):]/32768.;np.save('aud.npy',a.astype('f4'));x=sosfiltfilt(butter(3,[250,3600],'bandpass',fs=sr,output='sos'),a);e=np.sqrt(np.convolve(x**2,np.hanning(1200)/np.hanning(1200).sum(),'same'));tt=np.arange(len(e))/sr;k=slice(None,None,160)
for A,B in((0,10.7),(10.7,30)):
    m=(tt>=A)&(tt<B);e[m]/=np.percentile(e[m],96)
np.save('env.npy',np.stack([tt[k],np.clip(e[k],0,1.2)]))
