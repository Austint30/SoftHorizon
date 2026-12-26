sealed class Axis {
    double last, residual, trend, smooth, slow, previous, velocity, energy, curvature;
    bool valid;
    public double Step(double angle,double dt,double tau,double strength,double fine=.75) {
        double delta=Math.IEEERemainder(angle-last,360);
        last=angle;
        if(!valid || dt<=0 || dt>.25 || Math.Abs(delta)>25) velocity=previous=energy=curvature=smooth=slow=trend=residual=0;
        else {
            double k=dt/tau;
            // Exact solution for two cascaded filters over a constant-rate sample.
            // A steady turn produces equal residual and trend, cancelling the offset.
            double decay=Math.Exp(-k), equilibrium=-delta/k;
            trend=equilibrium+decay*(trend-equilibrium+k*(residual-equilibrium));
            residual=equilibrium+decay*(residual-equilibrium);
        }
        valid=true;

        double target=6*Math.Tanh(strength*(residual-trend)/3);
        smooth+=(target-smooth)*(1-Math.Exp(-dt/.025));
        slow+=(target-slow)*(1-Math.Exp(-dt/.13));
        // Restore small fast corrections lost to the output filter.
        // Limit the extra motion independently of the main six-degree limit.
        double detail=(target-smooth)+.65*(target-slow);
        double change=target-previous;
        double bend=change-velocity;
        previous=target;velocity=change;
        double weight=1-Math.Exp(-dt/.08);
        energy+=weight*(change*change-energy);
        curvature+=weight*(bend*bend-curvature);
        // Taper the boost as oscillations approach four samples per cycle.
        double confidence=Math.Clamp((2.1-curvature/(energy+1e-12))/.85,0,1);
        double extra=confidence*fine*.20*Math.Tanh(detail/.20);
        return Math.Clamp(smooth+extra,-6,6);
    }
    public static void Test(){
        foreach(int fps in new[]{30,45,90,144}){
            double dt=1.0/fps;
            var roll=new Axis();
            double end=0,peak=0;
            for(int j=0;j<=3*fps;j++){
                end=roll.Step((350+20*j*dt)%360,dt,.22,.275);
                peak=Math.Max(peak,Math.Abs(end));
            }
            if(peak<.75 || peak>1.2 || Math.Abs(end)>.001)throw new Exception("steady roll");
            if(roll.Step(50,.5,.22,.275)!=0)throw new Exception("pause reset");
            foreach(int hz in new[]{5,8,10}){
                var original=new Axis();var improved=new Axis();
                double before=0,after=0;
                for(int j=0;j<4*fps;j++){
                    double x=.1*Math.Sin(2*Math.PI*hz*j*dt);
                    double a=x+original.Step(x,dt,.22,.275,0);
                    double b=x+improved.Step(x,dt,.22,.275);
                    if(j>=fps){before+=a*a;after+=b*b;}
                }
                if(hz*4<fps && !(after<before))throw new Exception("fine turbulence");
            }
        }
    }
}


