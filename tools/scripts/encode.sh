#!/bin/bash
# Turns ClipFilmer's raw footage plus a sound file into an mp4 small enough for Discord's 20 MB limit.
# Run inside Film_Temp:   bash encode.sh Started_Blasting 68.6     (name without extension, length in seconds)
# Sound is Started_Blasting.wav by default. To use another file:   bash encode.sh Started_Blasting 68.6 path/to/sound.ogg
# Holds the first settled frame for 0.4 s so the props don't pop in, and fades out at the end.
E=$(echo "$2-0.35" | bc)
ffmpeg -v error -y -f mjpeg -r 30 -i "$1.mjpeg" -i "${3:-$1.wav}" -filter_complex "[0:v]trim=start_frame=12,setpts=PTS-STARTPTS,tpad=start=12:start_mode=clone,curves=all='0/0 0.25/0.24 0.6/0.57 0.8/0.755 0.9/0.875 1/1',fade=t=out:st=$E:d=0.35,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p[v];[1:a]apad,afade=t=out:st=$E:d=0.35[a]" \
  -map "[v]" -map "[a]" -t "$2" -c:v libx264 -preset medium -crf 19 -maxrate 1500k -bufsize 3000k -g 60 -colorspace bt709 -color_primaries bt709 -color_trc bt709 -c:a aac -b:a 160k -movflags +faststart "$1.mp4"
