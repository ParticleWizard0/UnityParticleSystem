Shader"Custom/Render"
{

    SubShader
    {
        
        //Render state
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }

        Pass
        {
            
            //Not writeen to depth buffer
            //They can blend
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct Particle
            {
                float3 position;
                float3 velocity;
                float lifetime;
                float age;
            };

            //Particles buffer, GPU memory pointer. StructuredBuffer = GPU array of structs
            StructuredBuffer<Particle> particles;

            //Vertex shader, receives SV_vertexID which is index of the particle. Unity does not pass a mesh. Vertex pulling
            float4 vert(uint id : SV_VertexID) : SV_POSITION
            {
                //Fetch GPU particle position.
                float3 pos = particles[id].position;

                            //For point rendering, or nothing appears
                            #ifdef UNITY_SUPPORTS_VERTEX_ID
                                gl_PointSize = 6.0;
                            #endif

                //Transofrms world space -> clip space -> screen.
                return UnityObjectToClipPos(float4(pos, 1));
            }

            //Particles drawn as white pixel with given point size
            float4 frag() : SV_Target
            {
                return float4(1, 1, 1, 1);
            }

            ENDCG

        }
    }
}