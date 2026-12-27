import numpy as np,scipy.io.wavfile as w
from scipy.signal import butter,sosfiltfilt
sr,a=w.read('../a.wav');a=a/32768.;np.save('aud.npy',a.astype('f4'));x=sosfiltfilt(butter(3,[250,3600],'bandpass',fs=sr,output='sos'),a);e=np.sqrt(np.convolve(x**2,np.hanning(1200)/np.hanning(1200).sum(),'same'));tt=np.arange(len(e))/sr
e=e/np.percentile(e,95);np.save('env.npy',np.stack([tt[::160],np.clip(e[::160],0,1.2)]))
