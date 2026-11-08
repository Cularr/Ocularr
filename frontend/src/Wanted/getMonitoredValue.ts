import { PropertyFilter } from 'Filters/Filter';

function getMonitoredValue(filters: PropertyFilter[]): boolean {
  const value = filters.find((f) => f.key === 'monitored')?.value ?? true;

  return Array.isArray(value) ? !!(value[0] ?? true) : !!value;
}

export default getMonitoredValue;
