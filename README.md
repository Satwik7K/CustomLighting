# Custom Lighting Model Playground

Four classic lighting models, Lambert, Blinn–Phong, toon (cel) shading and rim lighting, written from scratch in HLSL for Unity's Universal Render Pipeline (URP), plus a small interactive scene for comparing them on different shapes.

Demo video at :- https://youtu.be/5qHAO2WI1jo

## Why this project

I wanted to understand what actually happens between "a mesh and a light" and "a coloured pixel", instead of relying on built-in shaders. So the rules were:

- Every lighting model is written by hand in HLSL (no Shader Graph, and no Unity Lit shader doing the lighting).
- URP is used only for infrastructure: fetching the main light, transforming coordinates, reading ambient light.
- Each model builds on the previous one, so the code and the math stay easy to follow.

## What's in the scene

A single object sits at the centre of the screen, and the UI controls everything around it:

- **Shape:** switch the object between several meshes (sphere, cube and others).
- **Material:** pick the lighting model: Lambert, Blinn–Phong, Toon or Rim.
- **Properties:** *Color (RGB)* sliders for the base colour, plus each model's own parameters: Specularity and Shininess for Blinn–Phong, Bands and Softness for Toon, Power and Intensity for Rim. Sliders for models other than the selected one are hidden.
- **Rotation:** orbits the camera around the object.
- **Light Direction:** rotates the directional light.

Having separate camera and light sliders makes it easy to see which effects follow the light (diffuse, toon bands) and which follow the camera (specular, rim).

## The lighting models

**Notation.** All vectors are unit length, in world space, and point *away* from the surface point:

| Symbol | Meaning |
|---|---|
| $N$ | surface normal |
| $L$ | direction toward the light |
| $V$ | direction toward the camera |
| $H$ | half vector between $L$ and $V$ |

The dot product of two unit vectors is the cosine of the angle between them, $A \cdot B = \cos\theta$. Every model below is some function of one of these cosines.

### Ambient

Direct light alone leaves every surface facing away from the light completely black. Real scenes also have light bouncing in from the sky and surroundings, so I add an ambient term built from URP's spherical-harmonics probe, which stores a very low-resolution "how much light arrives from each direction" for the scene:

$$C_{ambient} = \text{SampleSH}(N) \cdot C_{base}$$

It depends only on the normal, not on the light direction, so it is not multiplied by $N \cdot L$. It belongs with the diffuse part. Specular and rim are light-dependent or view-dependent effects and do not receive ambient.

### 1. Lambert diffuse

A matte surface scatters light equally in all directions, so its brightness depends only on how much light *arrives*. A beam hitting a surface at an angle is spread over a larger area, and that stretch factor is exactly $\cos\theta$:

$$C_{diffuse} = \max(0,\; N \cdot L) \cdot C_{light} \cdot C_{base}$$

The $\max$ stops surfaces facing away from the light from receiving "negative light". The line where $N \cdot L = 0$ is the terminator, the boundary between lit and unlit.

### 2. Blinn–Phong specular

Specular light bounces off the surface like a mirror, so you only see it if the camera is positioned to catch the bounce. Instead of computing the reflected ray, Blinn–Phong asks a flipped question: for light going from $L$ to the eye $V$, what normal would a mirror need? The answer is the direction halfway between them:

$$H = \text{normalize}(L + V)$$

If the actual normal $N$ lines up with $H$, this pixel is in the highlight:

$$C_{specular} = \max(0,\; N \cdot H)^{s} \cdot k_s \cdot C_{light}$$

Here $s$ is the shininess and $k_s$ is the specular intensity. The exponent shrinks values below 1, so a higher $s$ gives a tighter highlight. The highlight is gated to $N \cdot L > 0$ so it never appears on a surface that receives no light.

$$C = C_{ambient} + C_{diffuse} + C_{specular}$$

### 3. Toon / cel shading

Toon shading quantises the continuous $N \cdot L$ value into $B$ flat bands. Scaling to $x = (N \cdot L) \cdot B$, `floor(x)` says *which band* the pixel is in, and `frac(x)` says *where inside it*:

$$\text{hard} = \frac{\lfloor x \rfloor}{B}$$

A hard step is a cliff and aliases badly. To soften the edge I apply `smoothstep` to the position inside the band, so one ramp repeats in every band:

$$s = \text{smoothstep}\big(0.5 - w,\; 0.5 + w,\; \text{frac}(x)\big), \qquad \text{smooth} = \frac{\lfloor x \rfloor + s}{B}$$

where $w$ is the edge softness. `smoothstep` first remaps its input to $t \in [0,1]$ and then applies the curve $S(t) = 3t^2 - 2t^3$. These constants are not arbitrary: $3$ and $-2$ are the unique solution for a cubic with $S(0)=0$, $S(1)=1$ and zero slope at both ends, which is what makes the edge ease in and out without visible corners.

### 4. Rim lighting

At the silhouette, the surface turns edge-on to the camera, so the normal is perpendicular to the view direction. $N \cdot V$ is therefore 1 where the surface faces the camera and 0 at the silhouette, and the rim is its inverse, sharpened with a power:

$$C_{rim} = (1 - \text{saturate}(N \cdot V))^{p} \cdot k_r \cdot C_{rim\_tint}$$

This is "Fresnel-like": it borrows the shape of the $(1 - N \cdot V)^5$ term in Schlick's Fresnel approximation, but not the physics. It does not depend on the light at all, which is why the rim also glows on the unlit side of the object.

## URP-specific notes

- **Light data:** `GetMainLight()` returns the main directional light. Its `direction` already points *toward* the light, so it is used as $L$ without negation. The `color` has intensity premultiplied.
- **Transforms:** positions use `TransformObjectToWorld`; normals use `TransformObjectToWorldNormal`, which applies the correct matrix for non-uniform scale (see below).
- **View vector:** $V$ is computed per pixel as `normalize(_WorldSpaceCameraPos - positionWS)`.
- **SRP Batcher:** material properties live in `CBUFFER_START(UnityPerMaterial)`.
- **Runtime material copies:** the UI edits runtime *copies* of each material instead of the shared assets, because changing a shared material in the Editor writes the change into the asset on disk.

## Project structure

```
Assets/
  Shaders/
    NormalViewer.shader   world-space normals as colour (debug tool)
    Lambert.shader
    BlinnPhong.shader
    Toon.shader
    Rim.shader
  Materials/
  Scenes/
  Scripts/                camera orbit, light rotation, shape/model switching, UI sliders
docs/images/              screenshots used in this README
exe/                      prebuilt Windows build of the playground
```

The shaders are the core of the project. The scripts are support code for the demo UI.

## Running it

**Option A: run the prebuilt build (Windows).** Open the `exe/` folder and run the `.exe`. Keep all the other files in that folder next to it, because the build needs them to start.

**Option B: open the project in Unity.** Add the project in Unity Hub. The editor version it was made with is recorded in `ProjectSettings/ProjectVersion.txt`, and Unity Hub will offer it. Open the main scene in `Assets/Scenes/` and press Play. The project uses the Universal 3D (URP) template.

## Problems I ran into and what I learned

### Vertex lighting breaks nonlinear lighting

I experimented with moving the lighting calculation into the vertex shader, because it is cheaper. For Lambert it looked almost identical, but toon and specular looked clearly jagged.

The cause is that the GPU only interpolates values *linearly* across a triangle, but lighting functions (`pow`, `floor`, `smoothstep`, the clamp at the terminator) are not linear. Computing lighting in the vertex shader means applying the function at the corners and then blending the *results*. Computing it in the fragment shader blends the *inputs* (normal, position) and applies the function at every pixel.

A worked toon example makes it concrete. Take an edge whose corners have $N \cdot L = 0.1$ and $0.9$, with 3 bands. Per pixel, the result is always one of the bands: 0, 1/3 or 2/3. Per vertex, the blend between the corner results produces values like 0.167 and 0.5 that are not bands at all, and the real band edge, which falls inside the triangle, can't be placed, so the visible edges follow the triangle layout.

Low-poly meshes are the *worst* case, not the best: fewer vertices means fewer samples. A specular highlight in the middle of a cube face is invisible to all four corners.

**Takeaway:** pass raw inputs (normal, position) from the vertex stage and compute nonlinear results per pixel. The extra cost is a few arithmetic operations per pixel, which is small next to the visual cost of getting this wrong.

### Rim lighting only works where normals vary smoothly

The rim shader looked great on the sphere but not on the other shapes. It was not a bug in the shader, it was the technique doing what it is defined to do. $1 - N \cdot V$ only measures how much a pixel's *normal* faces away from the camera, and it knows nothing about where the geometry ends. On a sphere, the normals sweep smoothly from facing the camera to edge-on, so a ring appears at the silhouette. On a cube face the normal is constant, so the whole face is shaded evenly and the silhouette gets no ring.


Ways around the limitation exist, such as smoothing the imported normals, but that makes lighting on flat faces look wrong. Real implementations of "outline" effects use different techniques: an inflated copy of the mesh, or edge detection on the depth or normal buffer. I treated this as a documented limitation of the technique instead of hiding it.

**Takeaway:** a shading technique comes with assumptions about its input data. Knowing why it fails is more useful than making it work on one shape.

### Directions and positions are not transformed the same way

Two related lessons came from getting the spaces right.

- **Normals under non-uniform scale.** Multiplying a normal by the same matrix as a position tilts it away from perpendicular when the object is squashed. Normals need the inverse-transpose of the matrix, which `TransformObjectToWorldNormal` applies. I confirmed it by scaling a sphere to $(3, 1, 1)$ and checking that the normal visualiser stayed correct.
- **Directions vs positions.** A directional light has the same $L$ everywhere, but the camera is a *point*, so $V$ differs at every pixel and requires each pixel's world position. Using the normal-transform function on a position is a silent bug: it ignores translation and normalises the result, so it compiles without complaint and gives wrong values.

**Takeaway:** a vector can mean a direction or a position, and the same data needs different math depending on which. Every dot product also requires both vectors to be in the same space.

### Dot products only mean "cosine" for unit vectors

$A \cdot B = |A||B|\cos\theta$, so any vector that isn't length 1 silently scales the result. The easiest place to get this wrong is the half vector: $L + V$ has a length between 0 and 2 depending on the angle between the light and the camera. Skipping the `normalize` on $H$ makes the highlight's brightness depend on where the camera is relative to the light. For example, a length of 1.2 raised to a shininess of 32 gives roughly 341 instead of 1.

The interpolated normal also needs re-normalising in the fragment shader, because blending two unit vectors gives a shorter one.

### Smooth toon bands are not just "hard bands with the edges blurred"

Writing the smooth version showed that the smoothing changes the design, not only the edge. Applying the ramp at the *middle* of each band (`frac = 0.5`), where it fits inside `[0, 1]`, makes the function behave like rounding instead of flooring. The edges move to the band centres, and the top band becomes reachable over a range of lighting values instead of only at exactly $N \cdot L = 1$.

Two smaller details came out of this. A softness of 0 produces a division by zero inside `smoothstep`, so the smooth version needs a small minimum softness. And I worked out where the `smoothstep` constants come from (its boundary conditions) instead of treating them as magic numbers.

### Ambient light and the energy model

With only direct light, the shadow side of every object was pure black, which looks flat and wrong. Ambient from `SampleSH(N)` fixed that, and it also lets the sky and ground colours show on the object, which a single constant colour cannot do.

Toon shading makes the ambient choice more interesting. Adding ambient to the banded diffuse keeps a smooth gradient in the shadow, which looks less like a cartoon. Blending between a shadow colour and the lit colour keeps the shadow flat, which suits the toon look better.

More generally, my models simply *add* diffuse and specular, which is not energy-conserving. A physically based model splits incoming light between the two so that more of one means less of the other.

## Limitations

- One directional light, and no shadows.
- No textures or normal maps.
- Not energy-conserving, and the specular highlight is not normalised.
- Rim lighting needs smooth normals (see above).

## What I would build next

- Shadows, using the main light's shadow coordinates.
- A loop over additional lights.
- Normal mapping.
- An energy-conserving, physically based specular (a microfacet model), compared against Blinn–Phong.
- Porting Lambert and Blinn–Phong to a small OpenGL or Vulkan renderer, to learn what Unity hides: the render loop, uploading light data and shader compilation.

## Process

This was a learning project, done with an AI tutor (Claude) guiding the order of topics and reviewing and correcting my shader code. I wrote the shaders; the camera, light, UI and material-switching scripts were generated and are support code, not the focus of the project.
