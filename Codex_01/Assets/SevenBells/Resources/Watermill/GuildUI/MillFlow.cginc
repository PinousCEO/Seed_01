#ifndef SEVENBELLS_MILL_FLOW
#define SEVENBELLS_MILL_FLOW

// Local time is the plaza clock minus the time the water needs to reach this cross-section.
// A mark moves smoothly around bends, stretches as it falls, and keeps its phase at the river.
half2 MillBrush(float localTime, float across)
{
    float bend = .045*sin(4.3*localTime+across*5.1)+.022*sin(9.7*localTime-across*3);
    float v = across+bend;
    float primary = .5+.5*cos(8.4*localTime-3.2*v+.78*sin(3.2*localTime+5*v));
    float secondary = .5+.5*cos(13.1*localTime+5.4*v+.52*sin(4.9*localTime-3*v));
    float threadA = 1-smoothstep(.018,.095,abs(v-.29));
    float threadB = 1-smoothstep(.022,.12,abs(v-.72));
    float tip = smoothstep(.65,.98,primary)*(.19+.81*threadA);
    tip += .70*smoothstep(.69,.98,secondary)*threadB;
    return half2(.55*primary+.45*secondary,saturate(tip));
}
#endif
