import { Pipe, PipeTransform } from '@angular/core';
import { PrDto } from '../../models';

@Pipe({ name: 'prsWithRisk', standalone: true })
export class PrsWithRiskPipe implements PipeTransform {
  transform(prs: PrDto[], level: string): number {
    if (level === 'SAFE') {
      return prs.filter(p => p.mergeRecommendation?.includes('SAFE TO MERGE') && !p.mergeRecommendation?.includes('NOT')).length;
    }
    return prs.filter(p => p.riskLevel === level).length;
  }
}
