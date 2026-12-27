import { Component, type ErrorInfo, type ReactNode } from 'react'

type ErrorBoundaryProps = {
  /** Rendered in place of the children after a render failure. */
  fallback: (reset: () => void) => ReactNode
  /** A change in this value, such as the current path, clears a previous failure. */
  resetKey?: string
  children: ReactNode
}

/**
 * Keeps a failure in one screen from blanking the whole application. Render
 * errors and failed lazy-loaded chunks both end up here.
 */
export class ErrorBoundary extends Component<
  ErrorBoundaryProps,
  { failed: boolean }
> {
  state = { failed: false }

  static getDerivedStateFromError() {
    return { failed: true }
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    // The user sees a friendly message; the technical detail stays in the console.
    console.error(error, info.componentStack)
  }

  componentDidUpdate(previous: ErrorBoundaryProps) {
    if (this.state.failed && previous.resetKey !== this.props.resetKey) {
      this.reset()
    }
  }

  reset = () => {
    this.setState({ failed: false })
  }

  render() {
    return this.state.failed
      ? this.props.fallback(this.reset)
      : this.props.children
  }
}
