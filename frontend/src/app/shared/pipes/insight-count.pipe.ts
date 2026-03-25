import { Pipe, PipeTransform } from '@angular/core';

@Pipe({ name: 'insightCount', standalone: true })
export class InsightCountPipe implements PipeTransform {
  transform(insights: Array<{ category: string }>, category: string): number {
    return insights.filter(i => i.category === category).length;
  }
}
