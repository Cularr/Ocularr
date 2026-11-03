export enum QualitySource {
  Unknown = 'unknown',
  Cam = 'cam',
  WebRip = 'webRip',
  Scan = 'scan',
  Retail = 'retail',
  Hybrid = 'hybrid',
  Digital = 'digital',
  Master = 'master',
}

export enum ResolutionTier {
  Unknown = 'unknown',
  ELQ = 'elq',
  LQ = 'lq',
  MQ = 'mq',
  HQ = 'hq',
  UHQ = 'uhq',
  Vector = 'vector',
}

export interface Revision {
  version: number;
  real: number;
  isRepack: boolean;
}

interface Quality {
  id: number;
  name: string;
  source: QualitySource;
  tier: ResolutionTier;
  minSize: number | null;
  maxSize: number | null;
  preferredSize: number | null;
}

export interface QualityModel {
  quality: Quality;
  revision: Revision;
}

export default Quality;
