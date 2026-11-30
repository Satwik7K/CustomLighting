## Progress
- [x] Phase 0: Setup
- [x] Phase 1: Normal visualizer
- [x] Phase 2: Lambert + vertex vs pixel
- [x] Phase 3: Blinn-Phong
- [x] Phase 4: Toon (hard + smooth bands working)
- [ ] Phase 5: Rim (scaffold given: V, NdotV, 1 - NdotV, pow, intensity)
- [ ] Phase 6: Playground UI + portfolio
Overall: ~45%
Concepts added: smoothstep/floor/frac banding, vertex vs fragment (linear interpolation vs nonlinear lighting),
low poly is worst for vertex lighting (few samples), N.V as "faces the camera" meter,
rim = (1 - N.V)^power, Fresnel-like (Schlick), rim is view-dependent only
Portfolio TODO: screenshot hard vs smooth toon at 2/3/5 bands