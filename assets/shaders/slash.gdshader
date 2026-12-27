// 镰刀的弧光。一块方形里画一道月牙：外缘是骨白刃口，往里是玫红、绯红、暗红，四周压墨线；
// 尾部被一道道同心的干笔飞白撕开。全部是硬边色块，配合游戏的画风。
shader_type canvas_item;
render_mode unshaded;

uniform float head = 1.0;      // 刀尖走到弧的哪里 0..1
uniform float tail = 0.0;      // 尾巴消散到哪里 0..1
uniform float span = 2.2;      // 弧的一半张角（弧度）
uniform float radius = 0.80;   // 刃口半径（方形半边长 = 1）
uniform float width = 0.30;    // 最宽处
uniform float ink = 0.018;     // 墨线粗细
uniform float seed = 0.0;
uniform float hot = 0.0;       // 0..1 整道弧往骨白推，命中的一瞬间用

const vec3 INK = vec3(0.114, 0.039, 0.070);
const vec3 DEEP = vec3(0.420, 0.043, 0.133);
const vec3 BLOOD = vec3(0.702, 0.070, 0.184);
const vec3 ROSE = vec3(0.910, 0.314, 0.416);
const vec3 BONE = vec3(0.985, 0.918, 0.895);

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7)) + seed * 7.13) * 43758.5453); }
float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float r = length(p);
	float a = atan(p.x, -p.y);                       // 正上方为 0，顺时针为正
	float s = (a + span) / (2.0 * span);             // 沿弧 0..1
	float u = (s - tail) / max(head - tail, 0.001);  // 在现存这一段里 0 = 尾 1 = 刀尖
	vec4 col = vec4(0.0);
	if (u > -0.02 && u < 1.02 && head > tail) {
		float uu = clamp(u, 0.0, 1.0);
		// 尾部细、靠近刀尖最宽，然后收成尖
		float prof = min(pow(uu, 0.75) * 1.12, pow((1.0 - uu) * 4.2, 0.62));
		prof = clamp(prof, 0.0, 1.0);
		float w = width * prof;
		float d = (radius - r) / max(w, 0.0001);     // 0 = 刃口 1 = 内侧
		// 干笔：细条沿弧走，越靠尾、越靠内越破
		float streak = noise(vec2(r * 46.0, a * 2.2)) * 0.65 + noise(vec2(r * 110.0, a * 3.5 + 9.0)) * 0.35;
		float tear = (1.0 - uu) * 1.05 + max(d, 0.0) * 0.42 - 0.22;
		float cut = (tear - streak) * 0.10;          // >0 = 被撕掉
		float sd = max(max(r - radius, (radius - w) - r), cut);
		float aa = fwidth(r) * 0.9;
		float line = ink * (0.35 + 0.65 * prof);
		float body = 1.0 - smoothstep(-aa, aa, sd);
		float edge = 1.0 - smoothstep(-aa, aa, sd - line);
		float wob = (streak - 0.5) * 0.16;
		vec3 c = DEEP;
		c = mix(c, BLOOD, step(d + wob, 0.74));
		c = mix(c, ROSE, step(d + wob, 0.34));
		c = mix(c, BONE, step(d + wob * 0.5, 0.15 + 0.10 * uu));
		c = mix(c, BONE, hot);
		col.rgb = mix(INK, c, body);
		col.a = edge * smoothstep(0.0, 0.03, prof);
	}
	COLOR = col * vec4(1.0, 1.0, 1.0, COLOR.a);
}
