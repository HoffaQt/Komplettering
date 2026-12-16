import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { AssignmentsPage } from './features/assignments/AssignmentsPage'
import './styles.css'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <AssignmentsPage />
  </StrictMode>,
)
