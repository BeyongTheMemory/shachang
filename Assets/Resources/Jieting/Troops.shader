Shader "Jieting/Troops" {
    Properties {
        _QArmy ("QArmy", 2D) = "white" {}
        _QGenerals ("QGenerals", 2D) = "white" {}
        _QCommand ("QCommand", 2D) = "white" {}
        _QWild ("QWild", 2D) = "white" {}
        _QOutlaws ("QOutlaws", 2D) = "white" {}
        _QMotion ("QMotion", 2D) = "white" {}
        _Infantry ("Infantry", 2D) = "white" {}
        _Chibi ("Chibi", 2D) = "white" {}
        _BitiEnemy ("BitiEnemy", 2D) = "white" {}
        _Kobayakawa ("Kobayakawa", 2D) = "white" {}
        _Tongguan ("Tongguan", 2D) = "white" {}
        _Squad ("Squad", 2D) = "white" {}
        _Tumu ("Tumu", 2D) = "white" {}
        _Mobei ("Mobei", 2D) = "white" {}
        _Yian ("Yian", 2D) = "white" {}
        _BattleFx ("BattleFx", 2D) = "white" {}
    }
    SubShader {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _QArmy, _QGenerals, _QCommand, _QWild, _QOutlaws, _QMotion, _Chibi, _BattleFx, _Yian, _Mobei, _Tumu, _Squad, _Tongguan, _BitiEnemy, _Kobayakawa, _Infantry;
            struct Varyings {
                float4 position : SV_POSITION;
                float3 uv : TEXCOORD0;
                fixed4 tint : COLOR;
            };
            Varyings vert(float4 vertex : POSITION, float3 uv : TEXCOORD0, fixed4 c : COLOR) {
                Varyings o;
                o.position=UnityObjectToClipPos(vertex);
                o.uv=uv;
                o.tint=c;
                return o;
            }
            // Shared jade and bronze palette, moving glint and pixel dissolve.
            fixed4 spirit(fixed4 art,float2 cell,fixed4 tint,float opacity) {
                float2 block=floor(cell*float2(96,80));
                float3 seed=frac(block.xyx*float3(.1031,.1030,.0973));
                seed+=dot(seed,seed.yzx+33.33);
                float noise=frac((seed.x+seed.y)*seed.z);
                float height=cell.y+.12*noise;
                float veil=smoothstep(.11,.50,height-tint.r*.86);
                float l=dot(art.rgb,float3(.45,.45,.10));
                half3 jade=lerp(half3(.01,.07,.16),half3(.06,.77,.72),saturate(l*1.85-.24));
                jade=lerp(jade,half3(.86,1,.97),smoothstep(.52,.88,l));
                float bronze=smoothstep(.10,.36,art.r-art.b)*smoothstep(.34,.73,art.r);
                half3 color=lerp(jade,half3(1,.81,.42)*min(1,l*1.57),bronze);
                float glint=saturate(1-abs(cell.y-tint.g*1.9+.31)*10);
                color+=half3(.34,.48,.39)*(.66*glint+1-veil);
                return fixed4(color,smoothstep(.36,.76,art.a)*tint.a*veil*opacity);
            }
            fixed4 frag(Varyings i) : SV_Target {
                float2 uv=i.uv.xy;
                if(i.uv.z < -7.5) {
                    return spirit(tex2D(_QCommand,uv),frac(uv*4),i.tint,.91);
                }
                if(i.uv.z < -6.5) {
                    // Sweep from our line to the back rank, on a coarse pixel grid.
                    float2 p=floor(uv*float2(240,216));
                    float t=i.tint.g;
                    float wave=sin(.082*p.x+15*t)*8+sin(.21*p.x-23*t)*4;
                    float depth=196*i.tint.r+wave-p.y+8;
                    float3 seed=frac(p.xyx*float3(.1031,.1030,.0973));
                    seed+=dot(seed,seed.yzx+33.33);
                    float spray=frac((seed.x+seed.y)*seed.z);
                    float crest=depth+spray*6;
                    float ripple=sin(depth*.26+p.x*.04+32*t)+sin(p.x*.123-27*t);
                    half3 water=lerp(half3(.015,.19,.38),half3(.03,.68,.77),saturate(1-depth*.015+.24*ripple));
                    if(crest<8 || ripple>1.83) water=half3(.69,1,1);
                    if(crest<4) water=half3(1,1,1);
                    float foam=step(0,crest)+step(.94,spray)*step(-10,crest);
                    float alpha=saturate(foam)*saturate(1.16-depth*.008)*smoothstep(0,.18,i.tint.r);
                    return fixed4(water,alpha*i.tint.a);
                }
                if(i.uv.z < -4.5) {
                    bool guard=i.uv.z < -5.5;
                    fixed4 art=tex2D(_Chibi,uv);
                    float2 cell=frac(uv*4);
                    return spirit(art,cell,i.tint,guard ? .94 : .89);
                }
                if(i.uv.z < -3.5) return i.tint;
                if(i.uv.z < -2.5) {
                    float2 p=uv*2-1;
                    float shade=saturate(1-dot(p,p));
                    return fixed4(i.tint.rgb,i.tint.a*shade*shade);
                }
                if(i.uv.z < -1.5) {
                    // A tapered, gold-edged arc follows the blade from high to low.
                    float2 p=uv*2-1;
                    float a=atan2(-p.y,p.x);
                    float lag=lerp(-1.12,1.23,i.tint.r)-a;
                    float width=smoothstep(0,.20,lag)*(1-smoothstep(.20,2.1,lag));
                    float d=abs(length(p)-.90);
                    float core=1-smoothstep(0,.022+.060*width,d);
                    float glow=1-smoothstep(0,.025+.18*width,d);
                    return fixed4(1,.57+.43*core,.12+.78*core,saturate(core+.42*glow)*width*i.tint.g);
                }
                fixed4 pixel=0;
                if(i.uv.z<0.5) pixel=tex2D(_QArmy,uv);
                else if(i.uv.z<1.5) pixel=tex2D(_QGenerals,uv);
                else if(i.uv.z<2.5) pixel=tex2D(_QCommand,uv);
                else if(i.uv.z<3.5) pixel=tex2D(_QWild,uv);
                else if(i.uv.z<4.5) pixel=tex2D(_QOutlaws,uv);
                else if(i.uv.z<5.5) pixel=tex2D(_QMotion,uv);
                else if(i.uv.z<6.5) pixel=tex2D(_Chibi,uv);
                else if(i.uv.z>14.5) pixel=tex2D(_Infantry,uv);
                else if(i.uv.z>13.5) pixel=tex2D(_Kobayakawa,uv);
                else if(i.uv.z>12.5) pixel=tex2D(_BitiEnemy,uv);
                else if(i.uv.z>11.5) pixel=tex2D(_Tongguan,uv);
                else if(i.uv.z>10.5) pixel=tex2D(_Squad,uv);
                else if(i.uv.z>9.5) pixel=tex2D(_Tumu,uv);
                else if(i.uv.z>8.5) pixel=tex2D(_Mobei,uv);
                else if(i.uv.z>7.5) pixel=tex2D(_Yian,uv);
                else return tex2D(_BattleFx,uv); // Preserve translucent light.
                half opacity=i.uv.z>10.5 ? smoothstep(.64,.86,pixel.a) : smoothstep(.38,.78,pixel.a);
                if(i.tint.a<.5) return fixed4(i.tint.rgb,opacity*i.tint.a);
                return fixed4(lerp(pixel.rgb,half3(1,.9,.71),(1-i.tint.a)*1.85),opacity);
            }
            ENDCG
        }
    }
}
