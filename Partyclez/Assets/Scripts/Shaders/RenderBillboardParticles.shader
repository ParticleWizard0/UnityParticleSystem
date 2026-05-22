//https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Graphics.DrawProceduralNow.html

Shader"Custom/RenderBillboardParticles"
{
    Properties
    {
        //Texture slot for particle image
        _MainTex ("Particle Texture", 2D) = "white" {}
        [HideInInspector] _SrcBlend ("Source Blend", float) = 5
        [HideInInspector] _DstBlend ("Destination Blend", float) = 10
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" } //Render in Unity's transparent queue https://docs.unity3d.com/462/Documentation/Manual/SL-SubshaderTags.html

        Pass
        {
            ZWrite Off //Particles dont write depth (avoid self occlusion, particles behind other could disappear incorrectly)
            //No need for separate shaders for each, change them at runtime in C#
            //https://docs.unity3d.com/Manual/SL-Blend.html
            Blend [_SrcBlend] [_DstBlend] 
            Cull Off //Capitalise both!!!! FOOL! for both sides of the quad to render
            
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert //For shader
            #pragma fragment frag //For shader

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float2 _TextureScrollSpeed;
            //Stretching
            float _StretchByVelocity;
            float _StretchAmount;
            float _MaxStretch;
            
            //Must match ParticleSystemGPU struct exactly, must read same bytes
            struct Particle
            {
    
                float3 position;
                float3 velocity;
                float lifetime;
                float age;
                float size;
                float4 colour;
                float hasSpawned; //Not used but must match
    
            };
            
            //Reads the particles but doesn't modify them as render only needs to see latest particle data
            StructuredBuffer<Particle> particles;
            
            //Vertex shader to fragment shader pass.
            struct VertexToFragment
            {
                float4 pos : SV_POSITION; //Where pixel belongs on screen
                float2 uv : TEXCOORD0; //What texture coords to sample
                float4 colour : COLOR0; //What colour / alpha to multiply by
            };

            //I am not using a mesh, quads are generated in the shader.
            //Helper defines 6 vertices of a quad
            float2 GetCornerOffSet(uint corner)
            {
                //6 vertices for 2 triagnles
    
                if (corner == 0)
                    return float2(-0.5, -0.5);
                if (corner == 1)
                    return float2(0.5, -0.5);
                if (corner == 2)
                    return float2(-0.5, 0.5);
                if (corner == 3)
                    return float2(-0.5, 0.5);
                if (corner == 4)
                    return float2(0.5, -0.5);
    
                return float2(0.5, 0.5);

            }

            //Respective UVs
            float2 GetCornerUV(uint corner)
            {
    
                if (corner == 0)
                    return float2(0, 0);
                if (corner == 1)
                    return float2(1, 0);
                if (corner == 2)
                    return float2(0, 1);
                if (corner == 3)
                    return float2(0, 1);
                if (corner == 4)
                    return float2(1, 0);
    
                return float2(1, 1);

            }
            
            //Helpful and explains SV_VertexID:
            //https://docs.unity3d.com/6000.3/Documentation/Manual/SL-HLSLSemantics.html
            VertexToFragment vert(uint vertexID : SV_VertexID)
            {
                    
                //Create output variable of VertexToFragment
                VertexToFragment output;
                
                //DrawProceduralNow provides a running vertexID, every 6 vertices represents one particle quad
                //Identify which particle this vertex belongs to
                uint particleIndex = vertexID / 6; //Divide 6 to get particle
                uint cornerIndex = vertexID % 6; //Modulo 6 to get which corner of that particle's quad
    
                //Fetch particle
                Particle p = particles[particleIndex];
    
                //SILLYNESS WAS HERE FAT FINGERED WRONG NUMBER FOR FLOAT DOUBLE CHECK YOU FOOL
                //Unity built in shader variables used here for world space camera psoition / view matrices for camera facing quads
                //Useful resource list https://docs.unity3d.com/2022.3/Documentation/Manual/SL-UnityShaderVariables.html
                //Build billboard axes from the camera, direction vector from particle to camera
                float3 toCamera = normalize(_WorldSpaceCameraPos - p.position); //Uniy exposes _WorldSpaceCameraPos, helps billboards always face camera.
    
                float3 worldUp;
                float3 right; //Horizontal axis
                float3 up; //Vertical axis
                
                if (_StretchByVelocity > 0.5 && length(p.velocity) > 0.001)
                {
        
                    //Stretch along particle velocity
                    up = normalize(p.velocity);
        
                    //Build a camera facing width axis
                    right = normalize(cross(toCamera, up));
                    //Rebuild so particle stays facing camera
                    up = normalize(cross(toCamera, right));

                }
                else
                {
                    
                    //Standard billboard
                    worldUp = float3(0, 1, 0);
                    right = normalize(cross(worldUp, toCamera));
                    up = normalize(cross(toCamera, right));

                }
            
                float stretch = saturate(length(p.velocity) * _StretchAmount);
                stretch = min(stretch, _MaxStretch);
    
                float width = p.size;
                float height = lerp(p.size, p.size + stretch, _StretchByVelocity);
    
                float2 quad = GetCornerOffSet(cornerIndex);
                quad.x *= width;
                quad.y *= height;
        
                //Get corner shape and UV
                //Offsets are in local quad space then scaled by size to give correct billboard dimensions
                //float2 quad = GetCornerOffSet(cornerIndex) * p.size;
                float2 uv = GetCornerUV(cornerIndex);
        
                //Essentially, take the particle centre and build a square around it oriented towards the camera
     
                //Convert centre into corner world position
                float3 worldPos = p.position + right * quad.x + up * quad.y;
    
                //Project to clip space for rasterization
                //Uses Unity built in UNITY_MATRIX_VP (view projection matrix)
                output.pos = mul(UNITY_MATRIX_VP, float4(worldPos, 1.0));
    
                //Pass UV and colour onward so fragement shader can shade the quads
                output.uv = uv;
                output.colour = p.colour;
    
                return output;
        
            }

            //Textures https://docs.unity3d.com/Manual/SL-SamplerStates.html
            float4 frag(VertexToFragment input) : SV_Target
            {
    
                //OLD Sample the texture and multiply by particle colour
                //float4 tex = tex2D(_MainTex, input.uv);
                //return tex * input.colour;
    
                // --- SCROLLING TEXTURE ---
                float2 scrolledUV = input.uv + _TextureScrollSpeed * _Time.y;
                //Texture sampling
                float4 tex = tex2D(_MainTex, scrolledUV);
                //Multiply returned texture colour by particle colour
                return tex * input.colour;

            }

            ENDCG

        }
    }
}

