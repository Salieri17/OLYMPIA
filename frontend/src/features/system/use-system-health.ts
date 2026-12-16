import { useQuery } from '@tanstack/react-query';
import { getReadiness } from './health-api';

export function useSystemHealth() {
  return useQuery({
    queryKey: ['system', 'health'],
    queryFn: ({ signal }) => getReadiness(signal),
    retry: false,
    refetchInterval: 30_000,
  });
}
