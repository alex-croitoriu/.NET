import { CategoryCards } from '../components/CategoryCards'
import { CtaBand } from '../components/CtaBand'
import { FeaturedListings } from '../components/FeaturedListings'
import { Hero } from '../components/Hero'
import { HowItWorks } from '../components/HowItWorks'
import { LandingFooter } from '../components/LandingFooter'
import { TrustSection } from '../components/TrustSection'
import { PageTransition } from '@/shared/ui/reveal'

/**
 * Full-bleed route (handle.fullBleed in routes.tsx): sections set their own max width so the
 * background waves and bands can span the viewport. The hero reveals on load through
 * <PageTransition>; every later section reveals when it scrolls into view.
 * `overflow-x-clip` contains the 200%-wide drifting wave layers without creating a scroll container.
 */
export function LandingPage() {
  return (
    <PageTransition className="overflow-x-clip">
      <Hero />
      <HowItWorks />
      <CategoryCards />
      <FeaturedListings />
      <TrustSection />
      <CtaBand />
      <LandingFooter />
    </PageTransition>
  )
}
