import { forwardRef, useEffect, useImperativeHandle, useRef } from 'react';
import { createFx } from '../fx/particles.js';
import useReducedMotion from '../hooks/useReducedMotion.js';

/** Canvas host for a particle config; exposes burst() to parents. */
const FxCanvas = forwardRef(function FxCanvas({ config, className }, ref) {
  const canvas = useRef(null);
  const sys = useRef(null);
  const reduced = useReducedMotion();

  useEffect(() => {
    sys.current = createFx(canvas.current, config, { animate: !reduced });
    return () => sys.current.destroy();
  }, [config, reduced]);

  useImperativeHandle(ref, () => ({ burst: (...a) => sys.current?.burst(...a) }), []);
  return <canvas ref={canvas} className={className} aria-hidden="true" />;
});

export default FxCanvas;
