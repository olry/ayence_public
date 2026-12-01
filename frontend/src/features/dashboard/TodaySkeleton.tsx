export function TodaySkeleton() {
  const Block = ({ w, h, mb = 0, delay = 0 }: { w: string | number; h: number; mb?: number; delay?: number }) => (
    <span className="sk" style={{ width: w, height: h, marginBottom: mb, animationDelay: `${delay}ms` }} />
  )
  const Head = () => (
    <div className="sk-head"><Block w={60} h={9} /><Block w={100} h={11} /></div>
  )
  return (
    <div className="today" aria-busy="true" aria-label="Loading">
      <div className="today-head">
        <div className="hero">
          <div className="sk-hero"><Block w={64} h={52} /><Block w={180} h={22} delay={60} /></div>
          <div className="sk-facts"><Block w={110} h={12} /><Block w={120} h={12} delay={40} /><Block w={90} h={12} delay={80} /></div>
        </div>
        <div className="sk-cta"><Block w={150} h={40} /><Block w={90} h={11} delay={60} /></div>
      </div>

      <div className="today-main">
        <div className="sk-card flush">
          <div className="sk-head ruled"><Block w={56} h={9} /><Block w={150} h={11} /></div>
          {Array.from({ length: 6 }).map((_, i) => (
            <div key={i} className="sk-row">
              <span><Block w={[130, 100, 160, 110, 140, 95][i]!} h={12} delay={i * 30} /><Block w={60} h={10} delay={i * 30 + 20} /></span>
            </div>
          ))}
        </div>
      </div>

      <div className="today-rail">
        <div className="sk-card">
          <Head />
          <div className="sk-bars">
            {[55, 32, 60, 24, 72, 18, 44].map((h, i) => <span key={i}><Block w="100%" h={h} delay={i * 50} /><Block w={22} h={9} delay={i * 50 + 20} /></span>)}
          </div>
        </div>
        <div className="sk-card">
          <Head />
          {[0, 1, 2].map((i) => (
            <div key={i} className="sk-line-row"><Block w={[120, 148, 100][i]!} h={11} mb={6} delay={i * 40} /><Block w="100%" h={3} delay={i * 40 + 20} /></div>
          ))}
        </div>
      </div>
    </div>
  )
}
