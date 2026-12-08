import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RequestDto, RequestSortField, RequestStatus } from '../../../api/models';
import { StatusChip } from '../../../shared/ui/status-chip';
import { PAGE_SIZES, RequestQuery } from '../data-access/request-query';

@Component({
  selector: 'app-request-table',
  imports: [
    DatePipe,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatCheckboxModule,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatTooltipModule,
    MatProgressBarModule,
    StatusChip,
  ],
  templateUrl: './request-table.html',
  styleUrl: './request-table.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RequestTable {
  readonly items = input.required<RequestDto[]>();
  readonly totalCount = input.required<number>();
  readonly query = input.required<RequestQuery>();
  readonly loading = input(false);
  readonly canChangeStatus = input<(status: RequestStatus) => boolean>(() => true);
  readonly selected = input.required<ReadonlySet<number>>();

  readonly sortChange = output<{
    sortBy: RequestSortField;
    sortDirection: RequestQuery['sortDirection'];
  }>();
  readonly pageChange = output<{ page: number; pageSize: number }>();
  readonly toggleRow = output<number>();
  readonly togglePage = output<number[]>();
  readonly changeStatus = output<RequestDto>();
  readonly openDetails = output<RequestDto>();

  protected readonly columns = [
    'select',
    'id',
    'title',
    'organizationName',
    'status',
    'priority',
    'assignedTo',
    'createdAt',
    'updatedAt',
    'actions',
  ];
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly sortDirection = computed(() =>
    this.query().sortDirection === 'Asc' ? 'asc' : 'desc',
  );
  protected readonly allSelected = computed(
    () => this.items().length > 0 && this.items().every((i) => this.selected().has(i.id)),
  );
  protected readonly someSelected = computed(
    () => !this.allSelected() && this.items().some((i) => this.selected().has(i.id)),
  );

  protected onSort(sort: Sort): void {
    this.sortChange.emit({
      sortBy: sort.active as RequestSortField,
      sortDirection: sort.direction === 'asc' ? 'Asc' : 'Desc',
    });
  }

  protected onPage(event: PageEvent): void {
    this.pageChange.emit({ page: event.pageIndex + 1, pageSize: event.pageSize });
  }

  protected toggleAll(): void {
    this.togglePage.emit(this.items().map((i) => i.id));
  }
}
