import { useEffect, useRef } from 'react'
import { NavLink, Outlet, ScrollRestoration, useLocation, useNavigate } from 'react-router'
import { useAuth } from '../auth/authContext'

const navLinkClass = ({ isActive }: { isActive: boolean }) =>
  [
    'inline-block px-3 py-2 text-white underline-offset-4 hover:underline',
    isActive ? 'font-semibold underline' : '',
  ].join(' ')

export function Layout() {
  const { state, signOut } = useAuth()
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const mainRef = useRef<HTMLElement>(null)
  const previousPathname = useRef(pathname)

  // A client-side page change is silent to screen readers and leaves keyboard focus on the old link.
  // Move focus to the new page's content, as a full page load would. Query string changes (the All
  // requests filters) keep focus where it is. This runs after the new page's own effects, so a page
  // must not focus anything as soon as it opens; pages only move focus in response to an action.
  useEffect(() => {
    if (previousPathname.current === pathname) return
    previousPathname.current = pathname
    // Without preventScroll the browser scrolls <main> to the top of the window, hiding the header.
    // <ScrollRestoration> below handles where the page is scrolled to.
    mainRef.current?.focus({ preventScroll: true })
  }, [pathname])

  async function handleSignOut() {
    try {
      await signOut()
    } finally {
      navigate('/sign-in', { replace: true })
    }
  }

  return (
    <div className="flex min-h-screen flex-col bg-slate-50 text-slate-900">
      {/* New pages open at the top; Back and Forward return to where the user was. */}
      <ScrollRestoration />
      <a
        href="#main"
        className="sr-only focus:not-sr-only focus:absolute focus:left-2 focus:top-2 focus:z-10 focus:bg-nhs-yellow focus:px-3 focus:py-2 focus:text-slate-900"
      >
        Skip to main content
      </a>

      <header className="bg-nhs-blue text-white">
        <div className="mx-auto flex max-w-5xl flex-wrap items-center justify-between gap-4 px-4 py-3">
          <NavLink to="/" className="text-xl font-bold tracking-tight text-white no-underline">
            MPFT Clinic Space
          </NavLink>
          {state.status === 'authenticated' && (
            <div className="flex flex-wrap items-center gap-4">
              <nav aria-label="Main">
                <ul className="flex gap-2">
                  <li>
                    <NavLink to="/" end className={navLinkClass}>
                      Home
                    </NavLink>
                  </li>
                  {state.user.role === 'Requester' && (
                    <>
                      <li>
                        <NavLink to="/my-requests" className={navLinkClass}>
                          My requests
                        </NavLink>
                      </li>
                      <li>
                        <NavLink to="/requests/new" className={navLinkClass}>
                          New request
                        </NavLink>
                      </li>
                    </>
                  )}
                  {state.user.role === 'Admin' && (
                    <li>
                      <NavLink to="/admin/requests" className={navLinkClass}>
                        All requests
                      </NavLink>
                    </li>
                  )}
                </ul>
              </nav>
              <p className="text-sm">
                <span className="sr-only">Signed in as </span>
                <span className="font-semibold">{state.user.fullName}</span> ({state.user.role})
              </p>
              <button
                type="button"
                onClick={handleSignOut}
                className="rounded border-2 border-white px-3 py-1 font-semibold text-white hover:bg-white hover:text-nhs-blue"
              >
                Sign out
              </button>
            </div>
          )}
        </div>
      </header>

      <main ref={mainRef} id="main" tabIndex={-1} className="mx-auto w-full max-w-5xl flex-1 px-4 py-8 focus:outline-none">
        <Outlet />
      </main>

      <footer className="border-t border-slate-200 bg-white">
        <p className="mx-auto max-w-5xl px-4 py-4 text-sm text-slate-600">
          Midlands Partnership University NHS Foundation Trust: clinical space requests
        </p>
      </footer>
    </div>
  )
}
