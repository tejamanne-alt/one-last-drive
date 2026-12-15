// (AutoLight: the game's shaders define neutral shadow macros where these are missing.) Unity's own defines them in
// every ForwardBase variant, so a lit pass without those guards (ComicOil) needs them here: neutral, no shadow.
#ifndef SHADOW_COORDS
    #define SHADOW_COORDS(idx1)
#endif
#ifndef TRANSFER_SHADOW
    #define TRANSFER_SHADOW(a)
#endif
#ifndef UNITY_LIGHT_ATTENUATION
    #define UNITY_LIGHT_ATTENUATION(destName, input, worldPos) float destName = 1.0;
#endif
