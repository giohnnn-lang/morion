#ifndef MORION_WIND_INCLUDED
#define MORION_WIND_INCLUDED
// Shared wind strength (WindDirector.cs): one number that rises and falls in slow gusts and picks up in rain.
//   _MorionWind = (strength, 1 when set, 0, 0)
// Grass and foliage multiply their sway by MorionWindStrength(); 1 when nothing has set it.
float4 _MorionWind;
float MorionWindStrength() { return _MorionWind.y > 0.5 ? _MorionWind.x : 1.0; }
#endif
